using NetMonitor.Domain.Entities;
using NetMonitor.Domain.Enums;

namespace NetMonitor.Application.Monitoring;

// Thông tin tối thiểu về một thiết bị cần kiểm tra
public record DeviceTarget(int Id, string Name, string IpAddress, int? Port, DeviceStatus CurrentStatus);

// Kết quả kiểm tra một thiết bị
public record CheckResult(bool IsUp, int? LatencyMs, string? Error);

// Kết quả kèm mã thiết bị, dùng để ghi vào database
public record CheckOutcome(int DeviceId, bool IsUp, int? LatencyMs, string? Error);

// Tóm tắt một vòng kiểm tra
public record CycleSummary(int Total, int Online, int Offline);