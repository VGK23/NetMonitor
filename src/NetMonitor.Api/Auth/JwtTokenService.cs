using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using NetMonitor.Application.Auth;
using NetMonitor.Domain.Entities;

namespace NetMonitor.Api.Auth;

public class JwtTokenService : ITokenService
{
    private readonly JwtOptions _options;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    public TokenResult CreateToken(User user)
    {
        var expires = DateTime.UtcNow.AddMinutes(_options.ExpireMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key));

        // SecuritTokenDescriptor là bản mô tả token 
        // (ai, vai trò gì, hạn bao lâu, ký bằng khóa nào)
        var descriptor = new SecurityTokenDescriptor 
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(AppClaims.Sub, user.Id.ToString()),
                new Claim(AppClaims.Name, user.UserName),
                new Claim(AppClaims.Role, user.Role.ToString())
            }),
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Expires = expires,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };

        // JsonWebTokenHandler.CreateToken - biến bản mô tả thành chuỗi
        // header.payload.signature
        var token = new JsonWebTokenHandler().CreateToken(descriptor);
        
        return new TokenResult(token, expires);
    }
}