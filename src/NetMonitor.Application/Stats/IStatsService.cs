using NetMonitor.Application.Common;

namespace NetMonitor.Application.Stats;

public interface IStatsService
{
    // Trả null nếu không có thiết bị đó
    Task<PagedResult<CheckLogDto>?> GetHistoryAsync(int deviceId, CheckHistoryQuery query);
    
    Task<DeviceStatsDto?> GetDeviceStatsAsync(int deviceId, StatsQuery query);

    Task<StatsOverviewDto> GetOverviewAsync(StatsQuery query);
}