using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;

using NetMonitor.Application.Monitoring;

namespace NetMonitor.Infrastructure.Monitoring;

public class DeviceChecker : IDeviceChecker
{
    private readonly MonitoringOptions _options;

    public DeviceChecker(MonitoringOptions options)
    {
        _options = options;
    }

    public async Task<CheckResult> CheckAsync(DeviceTarget target, CancellationToken ct)
    {
        // Đổi chuỗi thành địa chỉ, 
        // sai thì báo lỗi mà ko gửi gói
        if (!IPAddress.TryParse(target.IpAddress, out var ip))
            return new CheckResult(false, null, "Địa chỉ IP không hợp lệ");
        
        var attempts = Math.Max(1, _options.Attempts);
        var last = new CheckResult(false, null, "Chưa kiểm tra");

        for (var i = 0; i < attempts; i++)
        {
            ct.ThrowIfCancellationRequested();

            // Không có cổng thì ping,
            // Có cổng thì thử kết nối TCP
            last = target.Port is null
                ? await PingAsync(ip)
                : await TcpAsync(ip, target.Port.Value, ct);
            
            if (last.IsUp) return last; // Thành công thì không cần thử lại
        }

        return last;
    }

    private async Task<CheckResult> PingAsync(IPAddress ip)
    {
        try
        {
            using var ping = new Ping();
            // gửi một gói echo và đọi trả lời
            var reply = await ping.SendPingAsync(ip, _options.TimeoutMs);

            return reply.Status == IPStatus.Success
                ? new CheckResult(true, (int)reply.RoundtripTime, null)
                // reply.Status : có thể Success, TimeOut, DestinationHostUnreachable
                // lưu thẳng tên trạng thái vào cột Error
                : new CheckResult(false, null, Short(reply.Status.ToString()));
        }
        catch (Exception ex) when (ex is PingException or SocketException or InvalidOperationException)
        {
            return new CheckResult(false, null, Short(ex.InnerException?.Message ?? ex.Message));
        }
    }

    private async Task<CheckResult> TcpAsync(IPAddress ip, int port, CancellationToken ct)
    {
        using var client = new TcpClient(ip.AddressFamily);

        // Hủy khi hết timeout hoặc khi chương trình tắt
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(_options.TimeoutMs);

        // đo thời gian bắt tay làm độ trễ
        var sw = Stopwatch.StartNew();
        try
        {
            // thực hiện bắt tay 3 bước
            await client.ConnectAsync(ip, port, timeout.Token);
            sw.Stop();
            return new CheckResult(true, (int)sw.ElapsedMilliseconds, null);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // Hết timeout (ko phải do chương trình tắt)
            return new CheckResult(false, null, "TimedOut");
        }
        catch (SocketException ex)
        {
            // ConnectionRefused: máy còn sống nhưng cổng đóng
            // HostUnreachable, NetworkUnreachable: không tới được máy
            return new CheckResult(false, null, Short(ex.SocketErrorCode.ToString()));
        }
    }

    // Cột Error chuaw tới giới hạn độ dài,
    // cắt ngắn để log gọn
    private static string Short(string s) => s.Length <= 200 ? s : s[..200];
}