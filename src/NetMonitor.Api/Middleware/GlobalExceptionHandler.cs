using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using NetMonitor.Application.Common;

namespace NetMonitor.Api.Middleware;

//IExceptionHandler: Giao diện của .Net 
// để tự viết bộ xử lí lỗi, 
// trả "true" nghĩa là đã xử lí xong
public class GlobalExceptionHandler : IExceptionHandler 
{
    private readonly IProblemDetailsService _problemDetails;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        IProblemDetailsService problemDetails,
        ILogger<GlobalExceptionHandler> logger
    )
    {
        _problemDetails = problemDetails;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken
    )
    {
        ProblemDetails problem;

        if (exception is ConflictException)
        {
            // Lỗi do người dùng gửi dữ liệu trùng: 
            // chỉ đưa ra cảnh báo, ko phải lỗi hệ thống
            _logger.LogWarning("Xung đột dữ liệu: {Message}", exception.Message);

            problem = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Dữ liệu bị trùng",
                Detail = exception.Message
            };
        }
        else
        {
            // Lỗi bất ngờ: 
            // ghi đầy đủ vào log, 
            // nhưng chỉ trả thông báo chung cho client
            _logger.LogError(
                exception, "Lỗi không mong đợi khi xử lí {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path
            );

            problem = new ProblemDetails
            {
                // Lỗi 500 ko trả chi tiết ra ngoài mà chỉ nằm trong log
                Status = StatusCodes.Status500InternalServerError,
                Title = "Đã có lỗi xảy ra phía server",
                Detail = "Vui lòng thử lại sau. Nếu lỗi lặp lại, hãy báo kèm mã traceId."
            };
        }

        // traceId: mã định danh request
        // - chỉ cần tìm đúng dòng log theo mã này
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;
        httpContext.Response.StatusCode = problem.Status!.Value;

        return await _problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }
}