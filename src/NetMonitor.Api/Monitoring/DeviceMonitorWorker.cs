using System.Diagnostics;
using NetMonitor.Application.Monitoring;

namespace NetMonitor.Api.Monitoring;

public class DeviceMonitorWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly MonitoringOptions _options;
    private readonly ILogger<DeviceMonitorWorker> _logger;

    public DeviceMonitorWorker(
        IServiceScopeFactory scopeFactory,
        MonitoringOptions options,
        ILogger<DeviceMonitorWorker> logger
    )
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Giám sát thiết bị đang tắt (Monitoring:Enabled = false)");
            return;
        }

        var interval = TimeSpan.FromSeconds(Math.Max(5, _options.IntervalSeconds));
        _logger.LogInformation(
            "Bắt đầu giám sát thiết bị: chu kỳ {IntervalSeconds} giây, timeout {TimeoutMs} ms, thử tối đa {Attemps} lần",
            interval.TotalSeconds, _options.TimeoutMs, _options.Attempts
        );

        using var timer = new PeriodicTimer(interval);

        while (!stoppingToken.IsCancellationRequested)
        {
            // Hàm dưới là lớp bảo vệ cuối: lỗi ở vòng này chỉ ghi log
            // và chạy tiếp vòng sau
            await RunOnceAsync(stoppingToken);

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken)) break;
            }
            catch (OperationCanceledException)
            {
                break; // Chương trình đang tắt
            }
        }

        _logger.LogInformation("Đã dừng giám sát thiết bị");
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        try
        {
            // Mỗi vòng một scope mới, vì DbContext là loại scoped
            using var scope = _scopeFactory.CreateScope();
            var monitor = scope.ServiceProvider.GetRequiredService<IDeviceMonitor>();

            var sw = Stopwatch.StartNew();
            var summary = await monitor.RunCycleAsync(ct);
            sw.Stop();

            _logger.LogInformation(
                "Đã kiểm tra {Total} thiết bị: {Online} phản hồi, {Offline} không phản hồi ({ElapsedMs} ms)",
                summary.Total, summary.Online, summary.Offline, sw.ElapsedMilliseconds
            );
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Đang tắt, không phải lỗi
        }
        catch (Exception ex)
        {
            // Lỗi (ví dụ database tắt) không được làm sập service, vòng sau sẽ thử lại
            _logger.LogError(ex, "Vòng kiểm tra thiết bị thất bại, sẽ thử lại ở vòng sau");
        }
    }
}