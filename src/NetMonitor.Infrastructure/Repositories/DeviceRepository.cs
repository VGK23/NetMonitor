using Microsoft.EntityFrameworkCore;
using NetMonitor.Application.Devices;
using NetMonitor.Domain.Entities;
using NetMonitor.Infrastructure.Data;

namespace NetMonitor.Infrastructure.Repositories;

public class DeviceRepository : IDeviceRepository
{
    private readonly AppDbContext _db;

    public DeviceRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<(List<Device> Items, int TotalCount)> SearchAsync(DeviceQuery q)
    {
        var query = _db.Devices.AsNoTracking().Include(d => d.Group).AsQueryable();

        // Mỗi if thêm một where vào query
        // sẽ chưa có gì chạy ở database cho tới khi
        // CountAsync() và ToListAsync() được gọi

        if(!string.IsNullOrWhiteSpace(q.Search))
        {
            // Contains(S) được EF dịch thành LIKE '%s%' trong SQL
            // Lưu ý: SQL Server mặc định không biệt hoa, thường 
            // nên dù tìm "router" vẫn ra "Router chính"
            var s = q.Search.Trim();
            query = query.Where(d => d.Name.Contains(s) || d.IpAddress.Contains(s) || (d.Location != null && d.Location.Contains(s)));
        }

        if(q.Status is not null)
            query = query.Where(d => d.Status == q.Status);

        if(q.Type is not null)
            query = query.Where(d => d.Type == q.Type);
        
        if(q.GroupId is not null)
            query = query.Where(d => d.GroupId == q.GroupId);

        // CountAsync() - Đếm tổng số dòng khớp điều kiện -> tính tổng số trang
        var total = await query.CountAsync();

        //ToListAsync() - Lấy data của trang hiện tại
        var items = await query
            .OrderBy(d => d.Name)
            .ThenBy(d => d.Id)
            .Skip((q.Page - 1) * q.PageSize)
            .Take(q.PageSize)
            .ToListAsync();
        
        return (items, total);
    }

    public Task<Device?> GetByIdAsync(int id) =>
        _db.Devices
            .AsNoTracking()
            .Include(d => d.Group)
            .FirstOrDefaultAsync(d => d.Id == id); // Lấy dòng đầu tiện khớp hoặc null nếu ko có           

    public Task<Device?> GetForUpdateAsync(int id) =>
        _db.Devices
            .FirstOrDefaultAsync(d => d.Id == id);

    public async Task AddAsync(Device device)
    {
        _db.Devices.Add(device);
        await _db.SaveChangesAsync();
    }

    public Task SaveChangesAsync() => _db.SaveChangesAsync();

    public async Task DeleteAsync(Device device)
    {
        _db.Devices.Remove(device);
        await _db.SaveChangesAsync();
    }

    // AnyAsync - trả true/false cho câu hỏi
    // "Có dòng nào khớp không?" -> nhanh hơn đếm
    public Task<bool> GroupExistsAsync(int groupId) =>
        _db.DeviceGroups.AnyAsync(g => g.Id == groupId);

    public Task<bool> IpExistsAsync(string ipAddress, int? excludeId) =>
        _db.Devices.AnyAsync(d => 
            d.IpAddress == ipAddress && (
            excludeId == null ||
            d.Id != excludeId));
}