using System.ComponentModel.DataAnnotations;
using NetMonitor.Domain.Enums;

namespace NetMonitor.Application.Auth;

public class LoginRequest
{
    [Required]
    public string UserName {get; set;} = default!;

    [Required]
    public string Password {get; set;} = default!;
}

public record LoginResponse(string Token, DateTime ExpireAt, string UserName, UserRole Role);
public record CurrentUserDto(string? Id, string? UserName, string? Role);
public record UserDto(int Id, string UserName, UserRole Role);

public class CreateUserRequest
{
    [Required, StringLength(50, MinimumLength = 3)]
    [RegularExpression(@"^[a-zA-Z0-9._-]+$",
        ErrorMessage = "Tên đăng nhập chỉ gồm chữ không dấu, số, dấu chấm, gạch dưới, gạch ngang.")]
    public string UserName {get; set;} = default!;

    //BCrypt chỉ dùng tối đa 72 byte đầu của mật khẩu nên giới hạn 72 ký tự
    [Required, StringLength(72, MinimumLength = 8)]
    public string Password {get; set;} = default!;

    [EnumDataType(typeof(UserRole))]
    public UserRole Role {get; set;} = UserRole.Viewer;        
}