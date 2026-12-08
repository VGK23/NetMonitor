using NetMonitor.Application.Auth;

namespace NetMonitor.Infrastructure.Security;

public class BCryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 11;

    //Tính một lần khi lớp được dùng lần đầu, dùng cho VerifyDummy
    private static readonly string DummyHash =
        BCrypt.Net.BCrypt.HashPassword("dummy-password", WorkFactor);

    public string Hash(string password) =>
        BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    public bool Verify(string password, string hash) =>
        BCrypt.Net.BCrypt.Verify(password, hash);

    public void VerifyDummy(string password) =>
        BCrypt.Net.BCrypt.Verify(password, DummyHash);
}