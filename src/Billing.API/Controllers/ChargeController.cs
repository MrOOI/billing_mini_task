using Billing.API.Models.Charge;
using Billing.Application.UseCases.Charge;
using Microsoft.AspNetCore.Mvc;

namespace Billing.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChargeController : ControllerBase
{
    private readonly IChargeService _chargeService;

    public ChargeController(IChargeService chargeService) =>
        _chargeService = chargeService;

    /// <summary>
    /// Accountdan mablag' yechib oladi.
    /// Idempotent: bir xil externalTransactionId ni qayta yuborishda
    /// qayta charge qilinmasdan asl natija qaytariladi.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ChargeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(InsufficientFundsResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Charge(
        [FromBody] ChargeRequest request,
        CancellationToken ct)
    {
        var result = await _chargeService.ExecuteAsync(
            new ChargeCommand(
                request.AccountId,
                request.Amount,
                request.Currency,
                request.ExternalTransactionId),
            ct);

        return Ok(new ChargeResponse(
            result.LedgerEntryId,
            result.AccountId,
            result.NewBalance,
            result.Currency,
            result.ExternalTransactionId,
            result.CreatedAt,
            result.Idempotent));
    }
}
