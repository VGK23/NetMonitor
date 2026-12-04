namespace NetMonitor.Application.Groups;

public interface IDeviceGroupService
{
    Task<List<DeviceGroupDto>> GetAllAsync();
    Task<DeviceGroupDto?> GetByIdAsync(int id);
    Task<DeviceGroupDto> CreateAsync(SaveGroupRequest request);
    Task<DeviceGroupDto?> UpdateAsync(int id, SaveGroupRequest request);
    Task<bool> DeleteAsync(int id);
}