using Microsoft.AspNetCore.Mvc;
using NetMonitor.Application.Groups;

using Microsoft.AspNetCore.Authorization;
using NetMonitor.Application.Auth;

namespace NetMonitor.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GroupsController : ControllerBase
{
    private readonly IDeviceGroupService _service;
    private readonly ILogger<GroupsController> _logger;

    public GroupsController(IDeviceGroupService service, ILogger<GroupsController> logger)
    {
        _service = service;
        _logger = logger;
    }

    // GET /api/groups/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<DeviceGroupDto>> GetById(int id)
    {
        var group = await _service.GetByIdAsync(id);
        return group is null ? NotFound() : Ok(group);
    }

    // POST /api/groups
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<DeviceGroupDto>> Create(SaveGroupRequest request)
    {
        var created = await _service.CreateAsync(request);
        _logger.LogInformation("Đã thêm nhóm {GroupId} ({GroupName})", created.Id, created.Name);
        return CreatedAtAction(nameof(GetById), new {id = created.Id}, created);
    }

    // PUT /api/groups/1
    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<DeviceGroupDto>> Update(int id, SaveGroupRequest request)
    {
        var updated = await _service.UpdateAsync(id, request);
        if(updated is null)
        {
            _logger.LogWarning("Không tìm thấy nhóm {GroupId} để sửa", id);
            return NotFound();
        }

        _logger.LogInformation("Đã sửa nhóm {GroupId}", id);
        return Ok(updated);
    }

    // DELETE /api/groups/1
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        if(!await _service.DeleteAsync(id))
        {
            _logger.LogWarning("Không tìm thấy nhóm {GroupId} để xóa", id);
            return NotFound();
        }

        _logger.LogInformation("Đã xóa nhóm {GroupId}", id);
        return NoContent();
    } 
}