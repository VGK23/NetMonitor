using NetMonitor.Domain.Enums;

namespace NetMonitor.Application.Monitoring;

public static class StatusDecider
{
    // Từ trạng thái hiện tại, số lần thất bại liên tiếp
    // và kết quả lần kiểm tra này,
    // trả về trạng thái mới và số lần thất bại liên tiếp mới
    public static (DeviceStatus Status, int ConsecutiveFailures) Decide(
        DeviceStatus current, int consecutiveFailures, bool isUp, int failureThreshold
    )
    {
        // Thành công một lần là Online ngay xóa bộ đếm
        if (isUp) return (DeviceStatus.Online, 0);

        var failures = consecutiveFailures + 1;
        var threshold = Math.Max(1, failureThreshold);

        // Đủ số lần thất bại liên tiếp mới tin là hỏng,
        // chưa đủ thì giữ nguyên trạng thái cũ\
        return failures >= threshold
            ? (DeviceStatus.Offline, failures)
            : (current, failures);
    }
}