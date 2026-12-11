namespace NetMonitor.Application.Monitoring;

public interface IDeviceChecker
{
    Task<CheckResult> CheckAsync(DeviceTarget targer, CancellationToken ct);
}