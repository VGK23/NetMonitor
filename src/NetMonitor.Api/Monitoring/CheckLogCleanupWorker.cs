using NetMonitor.Application.Monitoring;

namespace NetMonitor.Api.Monitoring;

public class CheckLogCleaupWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly MonitoringOptions _options;
    private ILogger<CheckLogCleaupWorker> _logger;

    public CheckLogCleaupWorker(
        IServiceScopeFactory scopeFactory,
        MonitoringOptions options,
        ILogger<CheckLogCleaupWorker> logger
    )
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_options.RetentionDays <= 0)
        {
            _logger.LogInformation("Không dọn CheckLog (Monitoring:RetentionDays = 0)");
            return;
        }

        var interval = TimeSpan.FromHours(Math.Max(1, _options.CleanupIntervalHours));
        _logger.LogInformation(
            "Bắt đầu dọn CheckLog: giữ {RetentionDays} ngày, dọn mỗi {Interval} giờ",
            _options.RetentionDays, interval.TotalHours
        );

        using var timer = new PeriodicTimer(interval);

        while (!stoppingToken.IsCancellationRequested)
        {
            await CleanOnceAsync(stoppingToken);

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken)) break;
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task CleanOnceAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateAsyncScope();
            var repo = scope.ServiceProvider.GetRequiredService<IMonitoringRepository>();
            
            var cutoff = DateTime.UtcNow.AddDays(-_options.RetentionDays);
            var deleted = await repo.DeleteOldLogsAsync(cutoff, ct);

            // Không có gì để xóa thì không ghi log, tránh ngập log mỗi lần dọn
            if (deleted > 0)
                _logger.LogInformation(
                    "Đã xóa {Deleted} dòng CheckLog cũ hơn {RetentionDays} ngày",
                    deleted, _options.RetentionDays
                );
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // đang tắt, không phải lỗi
        }
        catch (Exception ex)
        {
            // Lỗi không được làm sập service, lần dọn sau sẽ thử
            _logger.LogError(ex, "Dọn CheckLog thất bại, sẽ thử lại ở lần sau");
        }
    }
}