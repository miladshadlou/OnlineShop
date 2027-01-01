using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OnlineShop.Application.Exceptions;

namespace OnlineShop.WebApi.ExceptionHandling;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not InsufficientStockException &&
            exception is not ProductVariantUnavailableException)
        {
            logger.LogError(
                exception,
                "An unhandled exception occurred.");

            return false;
        }

        var detail = exception switch
        {
            InsufficientStockException =>
                "موجودی محصول برای تعداد درخواستی کافی نیست.",

            ProductVariantUnavailableException =>
                "تنوع انتخاب‌شده محصول در حال حاضر قابل خرید نیست.",

            _ => "درخواست با وضعیت فعلی محصول سازگار نیست."
        };

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "Conflict",
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        httpContext.Response.StatusCode =
            StatusCodes.Status409Conflict;

        await httpContext.Response.WriteAsJsonAsync(
            problemDetails,
            cancellationToken);

        return true;
    }
}