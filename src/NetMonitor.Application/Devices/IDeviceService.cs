using NetMonitor.Application.Common;

namespace NetMonitor.Application.Devices;

// Interface cho biết bao gồm những hàm nào cần có nhưng ko bao gồm logic hàm
// Class nào thừa kế ( : IDeviceService) thì buộc phải cài đủ các hàm đó
public interface IDeviceService
{
    Task<PagedResult<DeviceDto>> GetPagedAsync(DeviceQuery query);
    
    // Task(DeviceDto?) - có thể trả về DeviceDto hoặc null
    Task<DeviceDto?> GetByIdAsync(int id);
    Task<DeviceDto> CreateAsync(CreateDeviceRequest request);
    Task<DeviceDto?> UpdateAsync(int id, UpdateDeviceRequest request);
    Task<bool> DeleteAsync(int id);
    Task<bool> GroupExistsAsync(int groupId);
}