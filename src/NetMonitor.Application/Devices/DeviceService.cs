// XỬ LÝ LOGIC NGHIỆP VỤ

using NetMonitor .Application.Common;
using NetMonitor.Domain.Entities;
using NetMonitor.Domain.Enums;

using System.Net;

namespace NetMonitor.Application.Devices;

public class DeviceService : IDeviceService
{
    private readonly IDeviceRepository _repo;

    public DeviceService(IDeviceRepository repo)
    {
        _repo = repo;
    }

    public async Task<PagedResult<DeviceDto>> GetPagedAsync(DeviceQuery query)
    {
        var (items, total) = await _repo.SearchAsync(query);

        return new PagedResult<DeviceDto>
        {
            Items = items.Select(ToDto).ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<DeviceDto?> GetByIdAsync(int id)
    {
        var device = await _repo.GetByIdAsync(id);
        return device is null ? null : ToDto(device);
    }

    public async Task<DeviceDto> CreateAsync(CreateDeviceRequest request)
    {
        var ip = NormalizeIp(request.IpAddress);
        if(await _repo.IpExistsAsync(ip, null))
            throw new ConflictException($"Địa chỉ IP {ip} đã được dùng cho thiết bị khác.");

        var device = new Device
        {
            Name = request.Name.Trim(),
            IpAddress = ip,
            Port = request.Port,
            Type = request.Type,
            Location = request.Location?.Trim(),
            GroupId = request.GroupId,
            Status = DeviceStatus.Unknown,
            IsActive = true
        };

        await _repo.AddAsync(device);

        // Đọc lại để lấy Group Name đúng 
        // vì thiết bị mới lưu chưa nạp vào bảng nhóm
        var created = await _repo.GetByIdAsync(device.Id);
        return ToDto(created!);
    }

    public async Task<DeviceDto?> UpdateAsync(int id, UpdateDeviceRequest request)
    {
        var device = await _repo.GetForUpdateAsync(id);
        if (device is null)
            return null;
        
        var ip = NormalizeIp(request.IpAddress);
        if(await _repo.IpExistsAsync(ip, id))
            throw new ConflictException($"Địa chỉ IP {ip} đã được dùng cho thiết bị khác.");

        device.Name = request.Name.Trim();
        device.IpAddress = ip;
        device.Port = request.Port;
        device.Type = request.Type;
        device.Location = request.Location?.Trim();
        device.GroupId = request.GroupId;
        device.IsActive = request.IsActive;

        await _repo.SaveChangesAsync();

        // Đọc lại để lấy Group Name
        var updated = await _repo.GetByIdAsync(id);
        return ToDto(updated!);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var device = await _repo.GetForUpdateAsync(id);
        if(device is null) return false;

        await _repo.DeleteAsync(device);
        return true;
    }

    public Task<bool> GroupExistsAsync(int groupId) => _repo.GroupExistsAsync(groupId);

    // "FE80:0:0:0:0:0:0:1" và "fe80::1" là cùng một địa chỉ,
    // đưa về một dạng chuẩn để so trùng cho đúng
    private static string NormalizeIp(string input)
    {
        var s = input.Trim();
        return IPAddress.TryParse(s, out var ip) ? ip.ToString() : s;
    }

    // Hàm đổi entity sang DTO (gọi là mapping)
    // Không dùng thư viện AutoMapper mà viết tay vì ít dòng và dễ hiểu luồng dữ liệu hơn
    private static DeviceDto ToDto(Device d) => new(
        d.Id, 
        d.Name, 
        d.IpAddress, 
        d.Port, 
        d.Type, 
        d.Location, 
        d.Status, 
        d.LastCheckedAt, 
        d.IsActive, 
        d.GroupId, 
        d.Group?.Name
    );
}