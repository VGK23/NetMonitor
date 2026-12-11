namespace NetMonitor.Application.Monitoring;

public interface IMonitoringRepository
{
    // Lấy các thiết bị đang bật giám sát
    Task<List<DeviceTarget>> GetActiveTargetsAsync(CancellationToken ct);

    // Ghi log kiểm tra  và cập nhật trạng thái cho các thiết bị,
    // trong một lần lưu
    Task SaveResultsAsync(IReadOnlyList<CheckOutcome> outcomes, DateTime checkedAtUtc, CancellationToken ct);
}