using NetMonitor.Application.Monitoring;
using NetMonitor.Domain.Enums;

namespace NetMonitor.Tests;

public class StatusDeciderTests
{
    [Theory]
    [InlineData(DeviceStatus.Unknown, 0)]
    [InlineData(DeviceStatus.Online, 0)]
    [InlineData(DeviceStatus.Online, 2)]
    [InlineData(DeviceStatus.Offline, 7)]
    public void Decide_WhenUp_BecomesOnlineAndResetsFailures(DeviceStatus current, int failures)
    {
        var (status, newFailures) = StatusDecider.Decide(current, failures, isUp: true, failureThreshold: 3);

        Assert.Equal(DeviceStatus.Online, status);
        Assert.Equal(0, newFailures);
    }

    [Fact]
    public void Decide_FirstFailureOfOnlineDevice_StaysOnline()
    {
        var (status, failures) = StatusDecider.Decide(DeviceStatus.Online, 0, isUp: false, failureThreshold: 3);
        
        Assert.Equal(DeviceStatus.Online, status);
        Assert.Equal(1, failures);
    }

    [Fact]
    public void Decide_FailureOfUnknownDevice_StaysUnknownUntilThreshold()
    {
        var (status, failures) = StatusDecider.Decide(DeviceStatus.Unknown, 1, isUp: false, failureThreshold: 3);

        Assert.Equal(DeviceStatus.Unknown, status);
        Assert.Equal(2, failures);
    }

    [Fact]
    public void Decide_ReachingThreshold_BecomesOffline()
    {
        var (status, failures) = StatusDecider.Decide(DeviceStatus.Online, 2, isUp: false, failureThreshold: 3);

        Assert.Equal(DeviceStatus.Offline, status);
        Assert.Equal(3, failures);
    }

    [Fact]
    public void Decide_AlreadyOffline_StaysOfflineAndKeepsCounting()
    {
        var (status, failures) = StatusDecider.Decide(DeviceStatus.Offline, 5, isUp: false, failureThreshold: 3);

        Assert.Equal(DeviceStatus.Offline, status);
        Assert.Equal(6, failures);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Decide_ThresholdBelowOne_IsTreatedAsOne(int threshold)
    {
        var (status, failures) = StatusDecider.Decide(DeviceStatus.Online, 0, isUp: false, failureThreshold: threshold);

        Assert.Equal(DeviceStatus.Offline, status);
        Assert.Equal(1, failures);
    }

}