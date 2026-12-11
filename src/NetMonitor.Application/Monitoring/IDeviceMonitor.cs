namespace NetMonitor.Application.Monitoring;

public interface IDeviceMonitor
{
    // Chạy đúng một vòng kiểm tra cho mọi thiết bị đang bật
    Task<CycleSummary> RunCycleAsync(CancellationToken ct);
}