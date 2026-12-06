using NetMonitor.Domain.Entities;

namespace NetMonitor.Application.Auth;

public record TokenResult(string Token, DateTime ExpiresAt);
public interface ITokenService
{
    TokenResult CreateToken(User user);
}