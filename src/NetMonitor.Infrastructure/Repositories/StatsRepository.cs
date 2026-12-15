using Microsoft.EntityFrameworkCore;
using NetMonitor.Application.Stats;
using NetMonitor.Domain.Entities;
using NetMonitor.Domain.Enums;
using NetMonitor.Infrastructure.Data;

namespace NetMonitor.Infrastructure.Repositories;

public class StatsRepository : IStatsRepository
{
    private readonly AppDbContext _db;

    public StatsRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<DeviceInfo?> GetDeviceAsync(int id) =>
        _db.Devices
            .AsNoTracking() // Chỉ đọc
            .Where(d => d.Id == id)
            .Select(d => new DeviceInfo(d.Id, d.Name, d.IpAddress, d.Status, d.LastCheckedAt))
            .FirstOrDefaultAsync();

    public async Task<(List<CheckLog> Items, int TotalCount)> GetHistoryAsync(
        int deviceId, DateTime? fromUtc, DateTime? toUtc, bool? isUp, int page, int pageSize
    )
    {
        var query = _db.CheckLogs
            .AsNoTracking()
            .Where(l => l.DeviceId == deviceId);

        if (fromUtc is not null)
            query = query.Where(l => l.CheckedAt >= fromUtc.Value);
        
        if (toUtc is not null)
            query = query.Where(l => l.CheckedAt <= toUtc.Value);

        if (isUp is not null)
            query = query.Where(l => l.IsUp == isUp.Value);

        var total = await query.CountAsync();

        // Mới nhất trước.
        // ThenBy theo Id để thứ tự ổn định khi 2 dòng cùng giờ
        var items = await query
            .OrderByDescending(l => l.CheckedAt)
            .ThenByDescending(l => l.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public async Task<CheckAggregate> GetDeviceAggregateAsync(int deviceId, DateTime sinceUtc)
    {
        var query = _db.CheckLogs
            .AsNoTracking()
            .Where(l => l.DeviceId == deviceId && l.CheckedAt >= sinceUtc);
        
        var total = await query.CountAsync();
        if (total == 0) return new CheckAggregate(0, 0, null, null, null, null);

        var up = await query.CountAsync(l => l.IsUp);

        // Lần thất bại có LatencyMs là null 
        // nên AVG, MIN, MAX của SQL tự bỏ qua chúng
        var avg = await query.AverageAsync(l => l.LatencyMs);
        var min = await query.MinAsync(l => l.LatencyMs);
        var max = await query.MaxAsync(l => l.LatencyMs);

        var lastFailure = await query
            .Where(l => !l.IsUp)
            .OrderByDescending(l => l.CheckedAt)
            .Select(l => (DateTime?)l.CheckedAt)
            .FirstOrDefaultAsync();
        
        return new CheckAggregate(total, up, avg, min, max, lastFailure);
    }

    public async Task<DeviceStatusCounts> GetStatusCountsAsync()
    {
        var rows = await _db.Devices
            .AsNoTracking()
            .GroupBy(d => new {d.IsActive, d.Status})
            .Select(g => new {g.Key.IsActive, g.Key.Status, Count = g.Count()})
            .ToListAsync();
        
        int Active(DeviceStatus s) => rows.Where(r => r.IsActive && r.Status == s).Sum(r => r.Count);

        return new DeviceStatusCounts(
            Active(DeviceStatus.Online),
            Active(DeviceStatus.Offline),
            Active(DeviceStatus.Unknown),
            rows.Where(r => !r.IsActive).Sum(r => r.Count)
        );
    }

    public async Task<(int Total, int Up)> GetSystemChecksAsync(DateTime sinceUtc)
    {
        // Chỉ tính các thiết bị đang bật giám sát
        var query = _db.CheckLogs
            .AsNoTracking()
            .Where(l => l.CheckedAt >= sinceUtc && l.Device.IsActive);
        
        var total = await query.CountAsync();
        var up = await query.CountAsync(l => l.IsUp);
        return (total, up);
    }

    public async Task<List<FailingDevice>> GetTopFailingAsync(DateTime sinceUtc, int top)
    {
        // Bước 1: đếm số lần thất bại theo thiết bị, lấy top
        var failing = await _db.CheckLogs
            .AsNoTracking()
            .Where(l => l.CheckedAt >= sinceUtc && !l.IsUp && l.Device.IsActive)
            .GroupBy(l => l.DeviceId)
            .Select(g => new {DeviceId = g.Key, Failures = g.Count()})
            .OrderByDescending(x => x.Failures)
            .ThenBy(x => x.DeviceId)
            .Take(top)
            .ToListAsync();

        if (failing.Count == 0) return new List<FailingDevice>();

        var ids = failing.Select(f => f.DeviceId).ToList();

        // Bước 2: tổng số lần kiểm tra của đúng các thiết bị đó
        var totals = await _db.CheckLogs
            .AsNoTracking()
            .Where(l => l.CheckedAt >= sinceUtc && ids.Contains(l.DeviceId))
            .GroupBy(l => l.DeviceId)
            .Select(g => new {DeviceId = g.Key, Total = g.Count()})
            .ToDictionaryAsync(x => x.DeviceId, x => x.Total);

        // Bước 3: tên và IP
        var devices = await _db.Devices
            .AsNoTracking()
            .Where(d => ids.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, d => new {d.Name, d.IpAddress});

        var result = new List<FailingDevice>();
        foreach (var f in failing)
        {
            // Thiết bị có thể vừa bị xóa giữa chừng
            if (!devices.TryGetValue(f.DeviceId, out var info)) continue;
            result.Add(new FailingDevice(
                f.DeviceId, info.Name, info.IpAddress, f.Failures, totals.GetValueOrDefault(f.DeviceId)
            ));
        }
        return result;
    }
}