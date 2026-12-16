// SERVICE CHỈ LO LOGIC:
// - THIẾT BỊ CÓ TỒN TẠI KHÔNG
// - TÍNH PHẦN TRĂM, LÀM TRÒN, GÁN MÚI GIỜ

using NetMonitor.Application.Common;

namespace NetMonitor.Application.Stats;

public class StatsService : IStatsService
{
    private readonly IStatsRepository _repo;

    public StatsService(IStatsRepository repo)
    {
        _repo = repo;
    }

    public async Task<PagedResult<CheckLogDto>?> GetHistoryAsync(int deviceId, CheckHistoryQuery query)
    {
        if (await _repo.GetDeviceAsync(deviceId) is null) return null;

        var (items, total) = await _repo.GetHistoryAsync(
            deviceId,
            query.From?.UtcDateTime,
            query.To?.UtcDateTime,
            query.IsUp,
            query.Page,
            query.PageSize
        );

        return new PagedResult<CheckLogDto>
        {
            Items = items
                .Select(l => new CheckLogDto(l.Id, l.IsUp, l.LatencyMs, l.Error, AsUtc(l.CheckedAt)))
                .ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<DeviceStatsDto?> GetDeviceStatsAsync(int deviceId, StatsQuery query)
    {
        var device = await _repo.GetDeviceAsync(deviceId);
        if (device is null) return null;

        var since = DateTime.UtcNow.AddHours(-query.Hours);
        var a = await _repo.GetDeviceAggregateAsync(deviceId, since);

        return new DeviceStatsDto(
            device.Id,
            device.Name,
            device.IpAddress,
            device.Status,
            query.Hours,
            a.Total,
            a.Up,
            a.Total - a.Up,
            Percent(a.Up, a.Total),
            a.AvgLatencyMs is null ? null : Math.Round(a.AvgLatencyMs.Value, 1),
            a.MinLatencyMs,
            a.MaxLatencyMs,
            AsUtc(device.LastCheckedAt),
            AsUtc(a.LastFailureAt)
        );
    }

    public async Task<StatsOverviewDto> GetOverviewAsync(StatsQuery query)
    {
        var since = DateTime.UtcNow.AddHours(-query.Hours);

        var counts = await _repo.GetStatusCountsAsync();
        var (total, up) = await _repo.GetSystemChecksAsync(since);
        var failing = await _repo.GetTopFailingAsync(since, query.Top);

        return new StatsOverviewDto(
            query.Hours,
            counts.Online + counts.Offline + counts.Unknown,
            counts.Inactive,
            counts.Online,
            counts.Offline,
            counts.Unknown,
            total,
            Percent(up, total),
            failing.Select(f => new FailingDeviceDto(
                    f.DeviceId, f.Name, f.IpAddress, f.Failures, f.Checks,
                    Percent(f.Checks - f.Failures, f.Checks)
            )).ToList());
    }

    // Không có lần kiểm tra nào thì trả null
    // (không có dữ liệu), không trả 0 hay 100
    private static double? Percent(int part, int whole) =>
        whole == 0 ? null : Math.Round(part * 100.0 / whole, 2);
    
    // Database trả DateTime không có múi giò
    // Gán Kind = Utc để JSON có chữ Z
    private static DateTime AsUtc(DateTime value) => 
        DateTime.SpecifyKind(value, DateTimeKind.Utc);
    
    private static DateTime? AsUtc(DateTime? value) =>
        value is null ? null : AsUtc(value.Value);
}