using NetMonitor.Domain.Entities;

namespace NetMonitor.Application.Auth;

public interface IUserRepository
{
    Task<User?> GetByUsernameAsync(string username);
    Task<User?> GetByIdAsync(int id);
    Task<List<User>> GetAllAsync();
    Task<bool> UserNameExistsAsync(string username);
    Task<bool> AnyAsync();
    Task AddAsync(User user);
}