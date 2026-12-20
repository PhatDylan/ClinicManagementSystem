using Hospital.Application.Common;
using Hospital.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Api.Middlewares;

public sealed class DomainExceptionMiddleware(RequestDelegate next, ILogger<DomainExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }

        catch (Exception ex)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            int statusCode;
            string message;

            switch (ex)
            {
                case DomainException:
                    statusCode = StatusCodes.Status400BadRequest;
                    message = ex.Message;
                    break;

                case KeyNotFoundException:
                    statusCode = StatusCodes.Status404NotFound;
                    message = "Không tìm thấy dữ liệu.";
                    break;

                case UnauthorizedAccessException:
                    statusCode = StatusCodes.Status403Forbidden;
                    message = "Bạn không có quyền thực hiện.";
                    break;

                case DbUpdateConcurrencyException:
                    statusCode = StatusCodes.Status409Conflict;
                    message = "Dữ liệu đã thay đổi. Vui lòng tải lại.";
                    break;

                case DbUpdateException:
                    statusCode = StatusCodes.Status409Conflict;
                    message = "Không thể lưu dữ liệu do ràng buộc Database.";
                    break;

                default:
                    statusCode = StatusCodes.Status500InternalServerError;
                    message = "Đã xảy ra lỗi hệ thống.";
                    break;
            }

            logger.LogError(ex, "Request failed. Path: {Path}, Status: {Status}", context.Request.Path, statusCode);

            context.Response.Clear();

            context.Response.StatusCode = statusCode;

            await context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail(message, statusCode));
        }
    }
}