using Microsoft.EntityFrameworkCore;
using NetMonitor.Application.Auth;
using NetMonitor.Domain.Entities;
using NetMonitor.Infrastructure.Data;

namespace NetMonitor.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _db;

    public UserRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<User?> GetByUsernameAsync(string username) =>
        _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserName == username);

    public Task<User?> GetByIdAsync(int id) =>
        _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);

    public Task<List<User>> GetAllAsync() =>
        _db.Users.AsNoTracking().OrderBy(u => u.UserName).ToListAsync();

    public Task<bool> UserNameExistsAsync(string username) =>
        _db.Users.AnyAsync(u => u.UserName == username);

    public Task<bool> AnyAsync() => _db.Users.AnyAsync();

    public async Task AddAsync(User user)
    {
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
    }
}