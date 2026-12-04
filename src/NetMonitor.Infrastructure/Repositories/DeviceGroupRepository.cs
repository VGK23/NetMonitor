using Microsoft.EntityFrameworkCore;
using NetMonitor.Application.Groups;
using NetMonitor.Domain.Entities;
using NetMonitor.Infrastructure.Data;

namespace NetMonitor.Infrastructure.Repositories;

public class DeviceGroupRepository : IDeviceGroupRepository
{
    private readonly AppDbContext _db;

    public DeviceGroupRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<GroupWithCount>> GetAllAsync()
    {
        var rows  =await _db.DeviceGroups
            .AsNoTracking()
            .OrderBy(g => g.Name)
            // g.Devices.Count được È dịch thành truy vấn đếm trong SQL
            // -> Ko cần phải tải tất cả danh sách thiết bị chỉ để đếm
            .Select(g => new {Group = g, Count = g.Devices.Count})
            .ToListAsync();
        
        return rows.Select(r => new GroupWithCount(r.Group, r.Count)).ToList();
    }

    public async Task<GroupWithCount?> GetByIdAsync(int id)
    {
        var row = await _db.DeviceGroups
            .AsNoTracking()
            .Where(g => g.Id == id)
            .Select(g => new {Group = g, Count = g.Devices.Count})
            .FirstOrDefaultAsync();
        
        return row is null ? null : new GroupWithCount(row.Group, row.Count);
    }

    public Task<DeviceGroup?> GetForUpdateAsync(int id) =>
        _db.DeviceGroups.FirstOrDefaultAsync(g => g.Id == id);
    
    public async Task AddAsync(DeviceGroup group)
    {
        _db.DeviceGroups.Add(group);
        await _db.SaveChangesAsync();
    }

    public Task SaveChangesAsync() => _db.SaveChangesAsync();

    // Xóa một nhóm thì thiết bị trong nhóm chỉ mất liên kết nhóm
    // chứ chúng ko bị xóa - GroupId thành null
    public async Task DeleteAsync(DeviceGroup group)
    {
        _db.DeviceGroups.Remove(group);
        await _db.SaveChangesAsync();
    }

    //So sánh ko biệt hoa, thường - khớp với unique index
    public Task<bool> NameExistsAsync(string name, int? excludeId) =>
        _db.DeviceGroups.AnyAsync(g => g.Name == name &&
                                        (excludeId == null ||
                                        g.Id != excludeId));
}