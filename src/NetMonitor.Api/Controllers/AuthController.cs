using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Client;

using NetMonitor.Api.Auth;
using NetMonitor.Application.Auth;

namespace NetMonitor.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService auth, ILogger<AuthController> logger)
    {
        _auth = auth;
        _logger = logger;
    }

    // POST /api/auth/login
    [HttpPost("login")]
    [AllowAnonymous] // mở cửa riêng cho login vì chưa đăng nhập thì chưa có token
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var result = await _auth.LoginAsync(request);

        if (result is null)
        {
            _logger.LogWarning("Đăng nhập thất bại cho tài khoản {Username}", request.UserName);
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Sai tên đăng nhập hoặc mật khẩu.");
        }

        _logger.LogInformation("Tài khoản {Username} đã đăng nhập", result.UserName);
        return Ok(result);
    }

    // GET /api/auth/me : xem token hiện tại đang đại diện cho ai
    [HttpGet("me")]
    public ActionResult<CurrentUserDto> Me()
    {
        return Ok(new CurrentUserDto(
            User.FindFirst(AppClaims.Sub)?.Value,
            User.FindFirst(AppClaims.Name)?.Value,
            User.FindFirst(AppClaims.Role)?.Value
        ));
    }
}