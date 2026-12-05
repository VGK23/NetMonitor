using NetMonitor.Domain.Entities;

namespace NetMonitor.Application.Devices;

public interface IDeviceRepository
{
    // (List<Device> Items, int TotalCount) - trả về 1 tuple gồm 2 phần tử: List<Device> và int TotalCount
    Task<(List<Device> Items, int TotalCount)> SearchAsync(DeviceQuery query);
    Task<Device?> GetByIdAsync(int id); // chỉ đọc, kèm Group
    Task<Device?> GetForUpdateAsync(int id); // có theo dõi, để sửa
    Task AddAsync(Device device);
    Task SaveChangesAsync();
    Task DeleteAsync(Device device);
    Task<bool> GroupExistsAsync(int groupId);
    Task<bool> IpExistsAsync(string ipAddress, int? excludeId);
}