using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusCommerce.Application.Common.Exceptions;
using NexusCommerce.Domain.Exceptions;
using ValidationException = NexusCommerce.Application.Common.Exceptions.ValidationException;

namespace NexusCommerce.API.Middleware;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        switch (exception)
        {
            case ValidationException validationEx:
                httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
                await httpContext.Response.WriteAsJsonAsync(
                    new HttpValidationProblemDetails(validationEx.Errors)
                    {
                        Status = StatusCodes.Status400BadRequest,
                        Title = "Validation Failed"
                    },
                    cancellationToken);
                return true;

            case NotFoundException notFoundEx:
                await WriteProblemDetailsAsync(
                    httpContext,
                    StatusCodes.Status404NotFound,
                    "Not Found",
                    notFoundEx.Message,
                    cancellationToken);
                return true;

            case DomainException domainEx:
                await WriteProblemDetailsAsync(
                    httpContext,
                    StatusCodes.Status400BadRequest,
                    "Business Rule Violation",
                    domainEx.Message,
                    cancellationToken);
                return true;

            case DbUpdateConcurrencyException concurrencyEx:
                _logger.LogWarning(concurrencyEx, "Concurrency conflict occurred while saving changes.");
                await WriteProblemDetailsAsync(
                    httpContext,
                    StatusCodes.Status409Conflict,
                    "Concurrency Conflict",
                    "Dữ liệu đã bị thay đổi bởi yêu cầu khác. Vui lòng tải lại và thử lại.",
                    cancellationToken);
                return true;

            default:
                _logger.LogError(exception, "Unhandled exception occurred.");
                return false;
        }
    }

    private static Task WriteProblemDetailsAsync(
        HttpContext httpContext,
        int statusCode,
        string title,
        string detail,
        CancellationToken cancellationToken)
    {
        httpContext.Response.StatusCode = statusCode;
        return httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail
            },
            cancellationToken);
    }
}
