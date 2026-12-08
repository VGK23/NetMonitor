using Microsoft.AspNetCore.Mvc;
using NetMonitor.Application.Common;
using NetMonitor.Application.Devices;

using Microsoft.AspNetCore.Authorization;
using NetMonitor.Application.Auth;

namespace NetMonitor.Api.Controllers;

[ApiController]

// [controller] tự thay bằng tên class bỏ chữ Controller
// ví dụ DevicesController -> [controller] = devices
// -> đường dẫn là /api/devices
[Route("api/[controller]")] 

public class DevicesController : ControllerBase
{
    private readonly IDeviceService _service;
    private readonly ILogger<DevicesController> _logger;

    public DevicesController(IDeviceService service, ILogger<DevicesController> logger)
    {
        _service = service;
        _logger = logger;
    }

    //GET /api/devices?search=router&page=1&pageSize=10
    [HttpGet]
    public async Task<ActionResult<PagedResult<DeviceDto>>> GetAll([FromQuery] DeviceQuery query)
    {
        // 200
        return Ok(await _service.GetPagedAsync(query));
    }

    //GET /api/devices/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<DeviceDto>> GetById(int id)
    {
        var device = await _service.GetByIdAsync(id);

        // NotFound - 404
        return device is null ? NotFound() : Ok(device);
    }

    //POST /api/devices
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<DeviceDto>> Create(CreateDeviceRequest request)
    {
        if (!await GroupIsValid(request.GroupId))
            return ValidationProblem(ModelState);
        
        var created = await _service.CreateAsync(request);
        _logger.LogInformation("Đã thêm thiết bị {DeviceId} ({IpAddress})", created.Id, created.IpAddress);

        // CreatedAtAction - 201, trả về đường dẫn tới resource vừa tạo
        return CreatedAtAction(nameof(GetById), new {id = created.Id}, created);
    }

    //PUT /api/devices/5
    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<DeviceDto>> Update(int id, UpdateDeviceRequest request)
    {
        if (!await GroupIsValid(request.GroupId))
            return ValidationProblem(ModelState);
        
        var updated = await _service.UpdateAsync(id, request);
        if (updated is null)
        {
            _logger.LogWarning("Không tìm thấy thiết bị {DeviceId} để sửa", id);
            return NotFound();
        }

        _logger.LogInformation("Đã sửa thiết bị {DeviceId}", id);
        return Ok(updated);
    }

    //DELETE /api/devices/5
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _service.DeleteAsync(id))
        {
            _logger.LogWarning("Không tìm thấy thiết bị {DeviceId} để xóa", id);
            return NotFound();
        }

        _logger.LogInformation("Đã xóa thiết bị {DeviceId}", id);
        return NoContent();
    }

    // Kiểm tra nhóm có tồn tại không
    // nếu không thì ghi lỗi vào ModelState
    private async Task<bool> GroupIsValid(int? groupId)
    {
        if(groupId is null) return true;
        if(await _service.GroupExistsAsync(groupId.Value)) return true;

        // Nếu groupId ko tồn tại, DB sẽ báo lỗi khóa ngoại và API trả 500
        // nên ta chủ động kiểm tra trước, trả về 400 kèm thông báo rõ ràng theo định dạng lỗi chuẩn của [ApiController]
        ModelState.AddModelError(nameof(CreateDeviceRequest.GroupId), $"Nhóm với Id {groupId} không tồn tại.");
        return false;
    }
}