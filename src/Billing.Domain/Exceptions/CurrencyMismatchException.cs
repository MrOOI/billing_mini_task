namespace Billing.Domain.Exceptions;

public sealed class CurrencyMismatchException : Exception
{
    public string OriginalCurrency { get; }
    public string RequestedCurrency { get; }

    public CurrencyMismatchException(string originalCurrency, string requestedCurrency)
        : base(
            $"Currency mos kelmadi: asl transaction currency '{originalCurrency}', " +
            $"so'ralgan currency '{requestedCurrency}'.")
    {
        OriginalCurrency  = originalCurrency;
        RequestedCurrency = requestedCurrency;
    }
}
