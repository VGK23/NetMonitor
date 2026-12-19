using Microsoft.EntityFrameworkCore;
using NetMonitor.Application.Monitoring;
using NetMonitor.Domain.Entities;
using NetMonitor.Domain.Enums;
using NetMonitor.Infrastructure.Data;

namespace NetMonitor.Infrastructure.Repositories;

public class MonitoringRepository : IMonitoringRepository
{
    private readonly AppDbContext _db;

    public MonitoringRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<DeviceTarget>> GetActiveTargetsAsync(CancellationToken ct) =>
        _db.Devices
            .AsNoTracking() // vì chỉ đọc
            .Where(d => d.IsActive)
            .OrderBy(d => d.Id)
            // chỉ lấy đúng các cột cần, ko nạp cả entity
            .Select(d => new DeviceTarget(
                d.Id, 
                d.Name, 
                d.IpAddress, 
                d.Port, 
                d.Status, 
                d.ConsecutiveFailures)
            )
            .ToListAsync(ct);
    
    public async Task SaveResultsAsync(
        IReadOnlyList<CheckOutcome>outcomes, DateTime checkedAtUtc, CancellationToken ct
    )
    {
        if (outcomes.Count == 0) return;

        // Nạp các thiết bị cần cập nhật bằng một truy vấn
        var ids = outcomes.Select(o => o.DeviceId).ToList();
        var devices = await _db.Devices
            .Where(d => ids.Contains(d.Id)) // Được EF dịch thành WHERE Id IN (...)
            .ToDictionaryAsync(d => d.Id, ct);
        
        foreach (var o in outcomes)
        {
            // Thiết bị có thể vừa bị xóa trong lúc đang kiểm tra
            if (!devices.TryGetValue(o.DeviceId, out var device)) continue;

            device.Status = o.NewStatus;
            device.ConsecutiveFailures = o.ConsecutiveFailures;
            device.LastCheckedAt = checkedAtUtc;

            _db.CheckLogs.Add(new CheckLog
            {
                DeviceId = o.DeviceId,
                IsUp = o.IsUp,
                LatencyMs = o.LatencyMs,
                Error = o.Error,
                CheckedAt = checkedAtUtc
            });
        }

        // Một lần lưu cho cả vòng: 
        // các thay đổi cùng thành công hoặc cùng thất bại
        // được gọi một lần và chạy trong một giao dịch (transaction): 
        // hoặc ghi đủ cả vòng, hoặc ko ghi gì
        await _db.SaveChangesAsync(ct); 
        
    }

    public Task<int> DeleteOldLogsAsync(DateTime cutoffUtc, CancellationToken ct) =>
        _db.CheckLogs
            .Where(l => l.CheckedAt < cutoffUtc)
            .ExecuteDeleteAsync(ct);
}