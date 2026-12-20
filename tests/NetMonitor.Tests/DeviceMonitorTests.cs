using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NetMonitor.Application.Monitoring;
using NetMonitor.Domain.Enums;

namespace NetMonitor.Tests;

public class DeviceMonitorTests
{
    private readonly Mock<IMonitoringRepository> _repo = new();
    private readonly Mock<IDeviceChecker> _checker = new();
    private readonly MonitoringOptions _options = new() { FailureThreshold = 3, MaxParallelChecks = 4 };

    // Kết quả mà repository nhận được khi monitor ghi cuối vòng
    private IReadOnlyList<CheckOutcome>? _saved;

    private DeviceMonitor CreateMonitor(params DeviceTarget[] targets)
    {
        _repo.Setup(r => r.GetActiveTargetsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(targets.ToList());
        
        _repo.Setup(r => r.SaveResultsAsync(
            It.IsAny<IReadOnlyList<CheckOutcome>>(), 
            It.IsAny<DateTime>(), 
            It.IsAny<CancellationToken>()))
                .Callback<IReadOnlyList<CheckOutcome>, DateTime, CancellationToken>((outcomes, _, _) => _saved = outcomes)
                .Returns(Task.CompletedTask);

        return new DeviceMonitor(_repo.Object, _checker.Object, _options, NullLogger<DeviceMonitor>.Instance);
    }

    private void CheckerReturns(int deviceId, CheckResult result) =>
    _checker.Setup(c => c.CheckAsync(It.Is<DeviceTarget>(t => t.Id == deviceId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

    private static DeviceTarget Target(int id, DeviceStatus status = DeviceStatus.Online, int failures = 0) =>
        new(id, $"Device {id}", $"10.0.0.{id}", null, status, failures);
    
    private static readonly CheckResult Up = new(true, 12, null);
    private static readonly CheckResult Down = new(false, null, "TimedOut");

    [Fact]
    public async Task RunCycle_NoTargets_ReturnsEmptySummaryAndSavesNothing()
    {
        var monitor = CreateMonitor();

        var summary = await monitor.RunCycleAsync(CancellationToken.None);

        Assert.Equal(new CycleSummary(0, 0, 0), summary);
        _repo.Verify(r => r.SaveResultsAsync(
            It.IsAny<IReadOnlyList<CheckOutcome>>(), 
            It.IsAny<DateTime>(), 
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RunCycle_DeviceIsUp_SavesOnlineAndResetsFailures()
    {
        var monitor = CreateMonitor(Target(1, DeviceStatus.Offline, failures: 5));

        CheckerReturns(1, Up);

        var summary = await monitor.RunCycleAsync(CancellationToken.None);

        var outcome = Assert.Single(_saved!);

        Assert.True(outcome.IsUp);
        Assert.Equal(DeviceStatus.Online, outcome.NewStatus);
        Assert.Equal(0, outcome.ConsecutiveFailures);
        Assert.Equal(12, outcome.LatencyMs);
        Assert.Equal(new CycleSummary(1, 1, 0), summary);
    }

    [Fact]
    public async Task RunCycle_FirstFailure_KeepsOnlineButCountsFailure()
    {
        var monitor = CreateMonitor(Target(1, DeviceStatus.Online, failures: 0));

        CheckerReturns(1, Down);

        var summary = await monitor.RunCycleAsync(CancellationToken.None);
        
        var outcome = Assert.Single(_saved!); // ! - báo biên dịch _saved chắc chắn đã được gán sau khi chạy monitor

        Assert.False(outcome.IsUp);
        Assert.Equal(DeviceStatus.Online, outcome.NewStatus);
        Assert.Equal(1, outcome.ConsecutiveFailures);
        Assert.Equal(new CycleSummary(1, 0, 1), summary);
    }

    [Fact]
    public async Task RunCycle_FailureReachesThreshold_BecomesOffline()
    {
        var monitor = CreateMonitor(Target(1, DeviceStatus.Online, failures: 2));
        CheckerReturns(1, Down);

        await monitor.RunCycleAsync(CancellationToken.None);

        var outcome = Assert.Single(_saved!);
        Assert.Equal(DeviceStatus.Offline, outcome.NewStatus);
        Assert.Equal(3, outcome.ConsecutiveFailures);
    }

    [Fact]
    public async Task RunCycle_CheckerThrows_ThatDeviceFailsButOthersAreStillSaved()
    {
        var monitor = CreateMonitor(Target(1), Target(2));
        CheckerReturns(1, Up);
        _checker.Setup(c => c.CheckAsync(It.Is<DeviceTarget>(t => t.Id == 2), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("boom"));

        var summary = await monitor.RunCycleAsync(CancellationToken.None);

        Assert.Equal(2, _saved!.Count);
        Assert.True(_saved.Single(o => o.DeviceId == 1).IsUp);

        var broken = _saved.Single(o => o.DeviceId == 2);
        Assert.False(broken.IsUp);
        Assert.Contains("InvalidOperationException", broken.Error);
        Assert.Equal(new CycleSummary(2, 1, 1), summary);
    }

    [Fact]
    public async Task RunCycle_SeveralDevices_SavesExactlyOnceForTheWholeCycle()
    {
        var monitor = CreateMonitor(Target(1), Target(2), Target(3));
        CheckerReturns(1, Up);
        CheckerReturns(2, Down);
        CheckerReturns(3, Up);

        await monitor.RunCycleAsync(CancellationToken.None);

        _repo.Verify(r => r.SaveResultsAsync(
            It.Is<IReadOnlyList<CheckOutcome>>(o => o.Count == 3),
            It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Fact]
    public async Task RunCycle_AlreadyCancelled_ThrowsAndSavesNothing()
    {
        var monitor = CreateMonitor(Target(1));
        CheckerReturns(1, Up);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => monitor.RunCycleAsync(cts.Token));
        
        _repo.Verify( r => r.SaveResultsAsync(
            It.IsAny<IReadOnlyList<CheckOutcome>>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}