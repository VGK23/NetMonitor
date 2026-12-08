using NetMonitor.Application.Auth;
using NetMonitor.Domain.Entities;
using NetMonitor.Domain.Enums;

namespace NetMonitor.Api.Auth;

public static class AdminSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        try
        {
            using var scope = services.CreateScope();
            var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

            // Đã có tài khoản thì thôi, chỉ tạo khi bảng Users đang  trống
            if (await users.AnyAsync()) return;

            var username = config["Seed:AdminUsername"];
            var password = config["Seed:AdminPassword"];

            if (string.IsNullOrWhiteSpace(username) || 
                string.IsNullOrWhiteSpace(password) ||
                password.Length < 8)
            {
                logger.LogWarning(
                    "Chưa có tài khoản nào và thiếu cấu hình Seed:AdminUsername / Seed:AdminPassword (Mật khẩu tối thiểu 8 ký tự), bỏ qua tạo Admin.");
                return;
            }

            await users.AddAsync(new User
            {
                UserName = username.Trim(),
                PasswordHash = hasher.Hash(password),
                Role = UserRole.Admin
            });

            logger.LogInformation("Đã tạo tài khoản Admin đầu tiên: {UserName}", username.Trim());
        }
        catch (Exception ex)
        {
            // Không để việc tạo Admin làm sập cả ứng dụng
            // ví dụ database chưa bật
            logger.LogError(ex, "Không tạo được tài khoản Admin ban đầu");
        }
    }
}