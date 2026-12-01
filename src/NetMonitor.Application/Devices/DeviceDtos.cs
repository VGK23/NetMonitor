// DTO có 3 loại:
// - Data trả ra
// - Data gửi lên khi thêm, sửa
// - Tham số truy vấn danh sách

using System.ComponentModel.DataAnnotations;
using NetMonitor.Application.Validation;
using NetMonitor.Domain.Enums;

namespace NetMonitor.Application.Devices;

// Data trả ra
public record DeviceDto
(
    int Id,
    string Name,
    string IpAddress,
    int? Port,
    DeviceType Type,
    string? Location,
    DeviceStatus Status,
    DateTime? LastCheckAt,
    bool IsActive,
    int? GroupId,
    string? GroupName
);

// DATA gửi lên khi thêm
public class CreateDeviceRequest
{
    // [something]: Data Annotation - kiểm tra dữ liệu

    // Required: không được thiếu / rỗng / toàn khoảng trắng
    //StringLength(n): tối đa n ký tự
    [Required, StringLength(100)] 
    public string Name {get; set;} = default!;

    [Required, ValidIpAddress]
    public string IpAddress {get; set;} = default!;

    [Range(1, 65535)] // Khoảng cho phép
    public int? Port {get; set;}

    [EnumDataType(typeof(DeviceType))] // enum phải thuộc danh sách
    public DeviceType Type {get; set;}
    
    [StringLength(200)]
    public string? Location {get; set;}

    public int? GroupId {get; set;}
}

// Khi sửa: có đủ các trường của Create, thêm IsActive
public class UpdateDeviceRequest : CreateDeviceRequest // UDR kế thừa CDR
{
    public bool IsActive {get; set;} = true;
}

// Tham số cho GET /api/devices?search=...&page=...
public class DeviceQuery
{
    [Range(1, int.MaxValue)]
    public int Page {get; set;} = 1;

    [Range(1, 100)] //Page Size ko quá 100 - chặn việc ai đó xin 1 triệu dòng 1 lần.
    public int PageSize {get; set;} = 10; 

    public string? Search {get; set;}
    public DeviceStatus? Status {get; set;}
    public DeviceType? Type {get; set;}
    public int? GroupId {get; set;}
}