using NetMonitor.Application.Common;
using NetMonitor.Domain.Entities;

namespace NetMonitor.Application.Auth;

public class UserService : IUserService
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;

    public UserService(IUserRepository users, IPasswordHasher hasher)
    {
        _users = users;
        _hasher = hasher;
    }

    public async Task<List<UserDto>> GetAllAsync()
    {
        var all = await _users.GetAllAsync();
        return all.Select(ToDto).ToList();
    }

    public async Task<UserDto?> GetByIdAsync(int id)
    {
        var user = await _users.GetByIdAsync(id);
        return user is null ? null : ToDto(user);
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest request)
    {
        var username = request.UserName.Trim();
        if (await _users.UserNameExistsAsync(username))
            throw new ConflictException($"Tên đăng nhập \"{username}\" đã tồn tại.");

        var user = new User
        {
            UserName = username,
            PasswordHash = _hasher.Hash(request.Password),
            Role = request.Role
        };

        await _users.AddAsync(user);
        return ToDto(user);
    }

    // Không bao giờ trả PasswordHash ra ngoài
    private static UserDto ToDto(User u) => new(u.Id, u.UserName, u.Role);
}