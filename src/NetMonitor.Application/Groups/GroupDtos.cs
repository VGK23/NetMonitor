using System.ComponentModel.DataAnnotations;

namespace NetMonitor.Application.Groups;

// Data trả ra
public record DeviceGroupDto(int Id, string Name, string? Description, int DeviceCount);

// Dùng chung cho thêm mới và sửa vì hai việc này cần cùng các trường
public class SaveGroupRequest
{
    [Required, StringLength(100)]
    public string Name {get; set;} = default!;

    [StringLength(500)]
    public string? Description {get; set;}
}