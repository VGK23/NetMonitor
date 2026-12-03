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

        var isV6 = s.Contains(':');
        var isV4Shape = s.Split('.').Length == 4; // IPv4 phải có đúng 4 phần

        return (isV6 || isV4Shape) && IPAddress.TryParse(s, out _)
            ? ValidationResult.Success
            : new ValidationResult("Địa chỉ IP không hợp lệ.");
    }
}