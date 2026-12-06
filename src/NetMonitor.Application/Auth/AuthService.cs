namespace NetMonitor.Application.Auth;

public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;

    public AuthService(IUserRepository users, IPasswordHasher hasher, ITokenService tokens)
    {
        _users = users;
        _hasher = hasher;
        _tokens = tokens;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        var user = await _users.GetByUsernameAsync(request.UserName.Trim());

        // Hàm trả null cho mọi kiểu thất bại (sai tên/ mật khẩu)
        // để controller trả cùng một thông báo

        if (user is null)
        {
            // Vẫn tồn tại thời gian băm như trường hợp có tài khoản, 
            // để không lộ tài khoản nào tồn tại
            _hasher.VerifyDummy(request.Password);
            return null;
        }

        if (!_hasher.Verify(request.Password, user.PasswordHash))
            return null;
        
        var token = _tokens.CreateToken(user);
        return new LoginResponse(token.Token, token.ExpiresAt, user.UserName, user.Role);
    }
}