namespace Billing.Application.UseCases.Charge;

public interface IChargeService
{
    Task<ChargeResult> ExecuteAsync(ChargeCommand command, CancellationToken ct = default);
}
