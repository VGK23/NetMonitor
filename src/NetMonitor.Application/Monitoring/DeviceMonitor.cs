using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using NetMonitor.Domain.Enums;

namespace NetMonitor.Application.Monitoring;

public class DeviceMonitor : IDeviceMonitor
{
    private readonly IMonitoringRepository _repo;
    private readonly IDeviceChecker _checker;
    private readonly MonitoringOptions _options;
    private readonly ILogger<DeviceMonitor> _logger;

    public DeviceMonitor(
        IMonitoringRepository repo,
        IDeviceChecker checker,
        MonitoringOptions options,
        ILogger<DeviceMonitor> logger
    )
    {
        _repo = repo;
        _checker = checker;
        _options = options;
        _logger = logger;
    }

    public async Task<CycleSummary> RunCycleAsync(CancellationToken ct)
    {
        var targets = await _repo.GetActiveTargetsAsync(ct);
        if (targets.Count == 0) return new CycleSummary(0, 0, 0);

        // Phần mạng chạy song song. Chỗ này không đụng tới database
        var results = new ConcurrentBag<CheckOutcome>(); 

        await Parallel.ForEachAsync(
            targets,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Max(1, _options.MaxParallelChecks),
                CancellationToken = ct
            },
            async (target, token) =>
            {
                try
                {
                    var r = await _checker.CheckAsync(target, token);
                    results.Add(new CheckOutcome(target.Id, r.IsUp, r.LatencyMs, r.Error));
                }
                catch (OperationCanceledException)
                {
                    throw; // Chương trình đang tắt, để dừng gọn
                }
                catch (Exception ex)
                {
                    // Một thiết bị lỗi bất ngờ không được làm hỏng cả vòng
                    _logger.LogError(ex, "Lỗi khi kiểm tra thiết bị {DeviceId} {IpAddress}",
                        target.Id, target.IpAddress);
                    results.Add(new CheckOutcome(target.Id, false, null, "Lỗi kiểm tra: " + ex.GetType().Name));
                }
            }
        );

        var outcomes = results.ToList();
        LogStatusChanges(targets, outcomes);

        // Phần database: một lần ghi tuần tự cho cả vòng
        await _repo.SaveResultsAsync(outcomes, DateTime.UtcNow, ct);

        var online = outcomes.Count(o => o.IsUp);
        return new CycleSummary(outcomes.Count, online, outcomes.Count - online);
    }

    // Chỉ ghi log khi trạng thái đổi, để log không bị ngập mỗi 30s
    private void LogStatusChanges(List<DeviceTarget> targets, List<CheckOutcome> outcomes)
    {
        var byId = targets.ToDictionary(t => t.Id);

        foreach (var o in outcomes)
        {
            var t = byId[o.DeviceId];
            var newStatus = o.IsUp ? DeviceStatus.Online : DeviceStatus.Offline;
            if (t.CurrentStatus == newStatus) continue;

            if (newStatus == DeviceStatus.Offline)
                _logger.LogWarning(
                    "Thiết bị {DeviceId} {DeviceName} ({IpAddress}) chuyển {OldStatus} sang Offline: {Error}",
                    t.Id, t.Name, t.IpAddress, t.CurrentStatus, o.Error
                );
            else
                _logger.LogInformation(
                    "Thiết bị {DeviceId} {DeviceName} ({IpAddress}) chuyển {OldStatus} sang Online ({LatencyMs} ms)",
                    t.Id, t.Name, t.IpAddress, t.CurrentStatus, o.LatencyMs
                );
        }
    }
}