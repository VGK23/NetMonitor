namespace NetMonitor.Api.Auth;

public class JwtOptions
{
    public string Issuer {get; set;} = "";
    public string Audience {get; set;} = "";
    public string Key {get; set;} = "";
    public int ExpireMinutes {get; set;} = 60;
}

// Tên các claim trong token.
// Đặt tên ngắn để payload trông gọn và dễ đọc
public static class AppClaims
{
    public const string Sub = "sub";
    public const string Name = "name";
    public const string Role = "role";
}