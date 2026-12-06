namespace NetMonitor.Application.Auth;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);

    // Chạy một lần băm "cho có" để thời gian phản hồi giống nhau
    // dù có tài khoản hay không
    void VerifyDummy(string password);
}