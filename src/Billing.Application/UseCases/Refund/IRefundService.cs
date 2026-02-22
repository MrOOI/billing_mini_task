namespace Billing.Application.UseCases.Refund;

public interface IRefundService
{
    Task<RefundResult> ExecuteAsync(RefundCommand command, CancellationToken ct = default);
}
