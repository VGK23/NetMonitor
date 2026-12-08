using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetMonitor.Application.Auth;

namespace NetMonitor.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Admin)] // cả controller chỉ Admin được vào
[Route("api/[controller]")]
public class UsersController : Controller
{
    private readonly IUserService _service;
    private readonly ILogger<UsersController> _logger;

    public UsersController(IUserService service, ILogger<UsersController> logger)
    {
        _service = service;
        _logger = logger;
    }

    //GET /api/users
    [HttpGet]
    public async Task<ActionResult<List<UserDto>>> GetAll()
    {
        return Ok(await _service.GetAllAsync());
    }

    //GET /api/users/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserDto>>GetById(int id)
    {
        var user = await _service.GetByIdAsync(id);
        return user is null ? NotFound() : Ok(user);
    }

    // POST /api/users
    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(CreateUserRequest request)
    {
        var created = await _service.CreateAsync(request);
        _logger.LogInformation("{Admin} đã tạo tài khoản {Username} với vai trò {Role}",
        User.Identity?.Name, created.UserName, created.Role);
        // User.Identity?.Name - lấy tên từ claim name

        return CreatedAtAction(nameof(GetById), new {id = created.Id}, created);
    }
}