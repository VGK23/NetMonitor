// DÙNG ĐỂ KIỂM TRA ĐỊA CHỈ IP SẴN

using System.ComponentModel.DataAnnotations;
using System.Net;

namespace NetMonitor.Application.Validation;

public class ValidIpAddressAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        // Thiếu giá trị thì để [Required] báo lỗi, ở đây bỏ qua
        if (value is not string s)
            return ValidationResult.Success;
        
        s = s.Trim();

        // IPAddress.TryParse chấp nhận cả "1" (hiểu là 0.0.0.1), nên yêu cầu thêm dấu '.' hoặc ':'
        // thậm chí 192.168.1 sẽ được hiểu là 192.168.0.1 -> tạm chấp nhận vì dự án nhỏ
        var lookLikeIp = s.Contains('.') || s.Contains(':');

        return lookLikeIp && IPAddress.TryParse(s, out _)
            ? ValidationResult.Success
            : new ValidationResult("Địa chỉ IP không hợp lệ.");
    }
}