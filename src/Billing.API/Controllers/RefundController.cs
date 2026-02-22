using Billing.API.Models.Charge;
using Billing.API.Models.Refund;
using Billing.Application.UseCases.Refund;
using Microsoft.AspNetCore.Mvc;

namespace Billing.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RefundController : ControllerBase
{
    private readonly IRefundService _refundService;

    public RefundController(IRefundService refundService) =>
        _refundService = refundService;

    /// <summary>
    /// Accountga mablag' qaytaradi (to'liq yoki qisman).
    /// Idempotent: bir xil externalTransactionId ni qayta yuborishda
    /// qayta refund qilinmasdan asl natija qaytariladi.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RefundResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Refund(
        [FromBody] RefundRequest request,
        CancellationToken ct)
    {
        var result = await _refundService.ExecuteAsync(
            new RefundCommand(
                request.OriginalTransactionId,
                request.Amount,
                request.Currency,
                request.ExternalTransactionId),
            ct);

        return Ok(new RefundResponse(
            result.LedgerEntryId,
            result.AccountId,
            result.RefundedAmount,
            result.NewBalance,
            result.Currency,
            result.OriginalTransactionId,
            result.ExternalTransactionId,
            result.CreatedAt,
            result.Idempotent));
    }
}
