namespace Billing.API.Models.Refund;

public record RefundRequest(
    string OriginalTransactionId,
    decimal Amount,
    string Currency,
    string ExternalTransactionId);
