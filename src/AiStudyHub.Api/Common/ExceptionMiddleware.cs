using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace AiStudyHub.Api.Common;

/// <summary>API-01.4: middleware xử lý lỗi toàn cục, response chuẩn { message, statusCode, timestamp }.</summary>
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Client đã ngắt kết nối: không phải lỗi server.
            context.Response.StatusCode = 499;
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted) throw;

            var (status, message, errors) = Map(ex);
            if (status >= 500)
                _logger.LogError(ex, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
            else
                _logger.LogWarning("{Status} on {Method} {Path}: {Message}", status, context.Request.Method, context.Request.Path, message);

            await WriteAsync(context, status, message, errors);
        }
    }

    private static (int, string, object?) Map(Exception ex) => ex switch
    {
        AppException app => (app.StatusCode, app.Message, app.Errors),
        DbUpdateConcurrencyException => (409, "Dữ liệu đã bị thay đổi bởi người khác, vui lòng tải lại.", null),
        BadHttpRequestException => (400, "Yêu cầu không hợp lệ.", null),
        JsonException => (400, "Dữ liệu JSON không hợp lệ.", null),
        // Không lộ chi tiết nội bộ cho client.
        _ => (500, "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.", null)
    };

    public static Task WriteAsync(HttpContext context, int status, string message, object? errors = null)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(new ErrorResponse(message, status, DateTime.UtcNow, errors));
    }
}
