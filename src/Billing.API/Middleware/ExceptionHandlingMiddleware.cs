using Billing.Domain.Exceptions;
using System.Text.Json;

namespace Billing.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    private static readonly JsonSerializerOptions _jsonOptions =
        new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next   = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (AccountNotFoundException ex)
        {
            _logger.LogWarning("Account topilmadi: {AccountId}", ex.AccountId);
            await WriteJson(context, StatusCodes.Status404NotFound,
                new { error = ex.Message });
        }
        catch (OriginalTransactionNotFoundException ex)
        {
            _logger.LogWarning("Asl transaction topilmadi: {OriginalTransactionId}", ex.OriginalTransactionId);
            await WriteJson(context, StatusCodes.Status404NotFound,
                new { error = ex.Message });
        }
        catch (InsufficientFundsException ex)
        {
            _logger.LogWarning(
                "Mablag' yetarli emas — balans: {Balance}, so'ralgan: {Amount}",
                ex.CurrentBalance, ex.RequestedAmount);

            await WriteJson(context, StatusCodes.Status409Conflict,
                new
                {
                    error          = "Insufficient funds.",
                    currentBalance = ex.CurrentBalance,
                    requestedAmount = ex.RequestedAmount
                });
        }
        catch (RefundExceedsOriginalAmountException ex)
        {
            _logger.LogWarning(
                "Refund miqdori limitdan oshdi — asl: {Original}, qaytarilgan: {Refunded}, so'ralgan: {Requested}",
                ex.OriginalAmount, ex.AlreadyRefunded, ex.RequestedRefund);

            await WriteJson(context, StatusCodes.Status422UnprocessableEntity,
                new
                {
                    error            = "Refund amount exceeds the refundable limit.",
                    originalAmount   = ex.OriginalAmount,
                    alreadyRefunded  = ex.AlreadyRefunded,
                    requestedRefund  = ex.RequestedRefund,
                    maxRefundable    = ex.MaxRefundable
                });
        }
        catch (CurrencyMismatchException ex)
        {
            _logger.LogWarning(
                "Currency mos kelmadi — asl: {Original}, so'ralgan: {Requested}",
                ex.OriginalCurrency, ex.RequestedCurrency);

            await WriteJson(context, StatusCodes.Status422UnprocessableEntity,
                new
                {
                    error             = "Currency mismatch.",
                    originalCurrency  = ex.OriginalCurrency,
                    requestedCurrency = ex.RequestedCurrency
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Kutilmagan xatolik yuz berdi");
            await WriteJson(context, StatusCodes.Status500InternalServerError,
                new { error = "An unexpected error occurred." });
        }
    }

    private static Task WriteJson(HttpContext context, int statusCode, object body)
    {
        context.Response.StatusCode  = statusCode;
        context.Response.ContentType = "application/json";
        return context.Response.WriteAsync(JsonSerializer.Serialize(body, _jsonOptions));
    }
}
