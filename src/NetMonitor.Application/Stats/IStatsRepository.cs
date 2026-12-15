using NetMonitor.Domain.Entities;
using NetMonitor.Domain.Enums;

namespace NetMonitor.Application.Stats;

// Các mô hình nhỏ để repository trả dữ liệu thô về cho service
public record DeviceInfo(int Id, string Name, string IpAddress, DeviceStatus Status, DateTime? LastCheckedAt);
public record CheckAggregate(int Total, int Up, double? AvglatencyMs, int? MinLatencyMs, int? MaxLatencyMs, DateTime? LastFailureAt);
public record DeviceStatusCounts(int Online, int Offline, int Unknown, int Inactive);
public record FailingDevice(int DeviceId, string Name, string IpAddress, int Failures, int checks);

public interface IStatsRepository
{
    Task<DeviceInfo?> GetDeviceAsync(int id);

    Task<(List<CheckLog> Items, int TotalCount)> GetHistoryAsync(
        int deviceId, DateTime? fromUtc, DateTime? toUtc, bool? isUp, int page, int pageeSize
    );

    Task<CheckAggregate> GetDeviceAggregateAsync(int deviceId, DateTime sinceUtc);

    Task<DeviceStatusCounts> GetStatusCountsAsync();

    Task<(int Total, int Up)> GetSystemChecksAsync(DateTime sinceUtc);

    Task<List<FailingDevice>> GetTopFailingAsync(DateTime sinceUtc, int top);
}