using System.ComponentModel.DataAnnotations;
using NetMonitor.Domain.Enums;

namespace NetMonitor.Application.Stats;

// Một dòng lịch sử kiểm tra
public record CheckLogDto(long Id, bool IsUp, int? LatencyMs, string? Error, DateTime CheckedAt);

// Tham số cho GET /api/devices/{id}/checks
public class CheckHistoryQuery
{
    [Range(1, int.MaxValue)]
    public int Page {get; set;} = 1;

    [Range(1, 200)]
    public int PageSize {get; set;} = 20;

    // Dùng DateTimeOffset để giờ gửi lên không bị hiểu nhầm múi giờ
    public DateTimeOffset? From {get; set;}
    public DateTimeOffset? To {get; set;}

    // true: chỉ lần kiểm tra thành công, 
    // false: chỉ lần thất bại, bỏ trống: cả hai
    public bool? IsUp {get; set;}
}

// Tham số cho các API thống kê
public class StatsQuery
{
    // Cửa sổ thời gian tính từ bây giờ lùi lại, tối đa 30 ngày
    [Range(1, 720)]
    public int Hours {get; set;} = 24;

    // Số thiết bị "hay lỗi nhất" trong tổng quan
    [Range(1, 50)]
    public int Top {get; set;} = 5;
}

// Thống kê một thiết bị
public record DeviceStatsDto(
    int DeviceId,
    string Name,
    string IpAddress,
    DeviceStatus Status,
    int WindowHours,
    int TotalChecks,
    int SuccessfulChecks,
    int FailedChecks,
    double? UptimePercent,
    double? AvgLatencyMs,
    int? MinLatencyMs,
    int? MaxLatencyMs,
    DateTime? lastCheckedAt,
    DateTime? LastFailureAt
);

// Một thiết bị trong danh sách hay lỗi nhất
public record FailingDeviceDto(
    int DeviceId,
    string Name,
    string IpAddress,
    int Failures,
    int Checks,
    double? UptimePercent
);

// Tổng quan cả hệ thống
public record StatsOverviewDto(
    int WindowHours,
    int ActiveDevices,
    int InactiveDevices,
    int Online,
    int Offline,
    int Unknown,
    int TotalChecks,
    double? UptimePercent,
    List<FailingDeviceDto> TopFailing
);