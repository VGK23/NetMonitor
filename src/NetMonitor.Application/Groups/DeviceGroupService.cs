using NetMonitor.Application.Common;
using NetMonitor.Domain.Entities;

namespace NetMonitor.Application.Groups;

public class DeviceGroupService : IDeviceGroupService
{
    private readonly IDeviceGroupRepository _repo;

    public DeviceGroupService(IDeviceGroupRepository repo)
    {
        _repo = repo;
    }

    public async Task<List<DeviceGroupDto>> GetAllAsync()
    {
        var rows = await _repo.GetAllAsync();
        return rows.Select(ToDto).ToList();
    }

    public async Task<DeviceGroupDto?> GetByIdAsync(int id)
    {
        var row = await _repo.GetByIdAsync(id);
        return row is null ? null : ToDto(row);
    }

    public async Task<DeviceGroupDto> CreateAsync(SaveGroupRequest request)
    {
        var name = request.Name.Trim();
        if(await _repo.NameExistsAsync(name, null))
            throw new ConflictException($"Nhóm \"{name}\" đã tồn tại");
        
        var group = new DeviceGroup
        {
            Name = name,
            Description = request.Description?.Trim()
        };

        await _repo.AddAsync(group);
        return new DeviceGroupDto(group.Id, group.Name, group.Description, 0);
    }

    public async Task<DeviceGroupDto?> UpdateAsync(int id, SaveGroupRequest request)
    {
        var group = await _repo.GetForUpdateAsync(id);
        if (group is null) return null;

        var name = request.Name.Trim();
        if (await _repo.NameExistsAsync(name, id))
            throw new ConflictException($"Nhóm \"{name}\" đã tồn tại.");

        group.Name = name;
        group.Description = request.Description?.Trim();
        await _repo.SaveChangesAsync();

        var updated = await _repo.GetByIdAsync(id);
        return ToDto(updated!);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var group = await _repo.GetForUpdateAsync(id);
        if (group is null) return false;

        await _repo.DeleteAsync(group);
        return true;
    }

    private static DeviceGroupDto ToDto(GroupWithCount r) =>
        new(r.Group.Id, r.Group.Name, r.Group.Description, r.DeviceCount);
}