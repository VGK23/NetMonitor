using NetMonitor.Domain.Entities;

namespace NetMonitor.Application.Groups;

// Nhóm kèm số thiết bị trong nhóm
public record GroupWithCount(DeviceGroup Group, int DeviceCount);

public interface IDeviceGroupRepository
{
    Task<List<GroupWithCount>> GetAllAsync();
    Task<GroupWithCount?> GetByIdAsync(int id);
    Task<DeviceGroup?> GetForUpdateAsync(int id);
    Task AddAsync(DeviceGroup group);
    Task SaveChangesAsync();
    Task DeleteAsync(DeviceGroup group);
    Task<bool> NameExistsAsync(string name, int? excludeId);
}