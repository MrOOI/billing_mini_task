using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Domain.Exceptions;
using Billing.Domain.Interfaces;

namespace Billing.Application.UseCases.Refund;

public class RefundService : IRefundService
{
    private readonly IAccountRepository _accounts;
    private readonly ILedgerEntryRepository _ledger;
    private readonly IUnitOfWork _uow;

    public RefundService(
        IAccountRepository accounts,
        ILedgerEntryRepository ledger,
        IUnitOfWork uow)
    {
        _accounts = accounts;
        _ledger   = ledger;
        _uow      = uow;
    }

    public async Task<RefundResult> ExecuteAsync(RefundCommand command, CancellationToken ct = default)
    {
        // ── Tez yo'l idempotency tekshiruvi (transaction tashqarisida) ──────────
        var existing = await _ledger.GetByExternalTransactionIdAsync(command.ExternalTransactionId, ct);
        if (existing is { Type: LedgerEntryType.Refund })
            return ToIdempotentResult(existing);

        // ── SERIALIZABLE transaksiyali refund ────────────────────────────────────
        // RepeatableRead o'rniga Serializable ishlatiladi: PostgreSQL SSI (Serializable
        // Snapshot Isolation) bir xil asl charge ga parallel refund lar mavjudligini
        // aniqlaydi va birini 40001 (serialization_failure) xatosi bilan qayta urinishga
        // majburlaydi — bu "over-refund" (haddan oshiq qaytarish) ni oldini oladi.
        RefundResult? result = null;

        await _uow.ExecuteInTransactionAsync(async () =>
        {
            // Transaction ichida idempotency ni qayta tekshirish (race condition himoyasi).
            var existingInTx = await _ledger.GetByExternalTransactionIdAsync(command.ExternalTransactionId, ct);
            if (existingInTx is { Type: LedgerEntryType.Refund })
            {
                result = ToIdempotentResult(existingInTx);
                return;
            }

            // Asl charge yozuvini topish — faqat Charge turi qabul qilinadi.
            var originalCharge = await _ledger.GetByExternalTransactionIdAsync(command.OriginalTransactionId, ct);
            if (originalCharge is null || originalCharge.Type != LedgerEntryType.Charge)
                throw new OriginalTransactionNotFoundException(command.OriginalTransactionId);

            // Currency mos kelishini tekshirish.
            if (!string.Equals(originalCharge.Currency, command.Currency, StringComparison.OrdinalIgnoreCase))
                throw new CurrencyMismatchException(originalCharge.Currency, command.Currency);

            // Account ni write lock bilan olish (SELECT … FOR UPDATE).
            // Parallel charge / refund lar bu yerda navbatda turadi.
            var account = await _accounts.GetByIdForUpdateAsync(originalCharge.AccountId, ct)
                          ?? throw new AccountNotFoundException(originalCharge.AccountId);

            // Account lock olingandan KEYIN umumiy qaytarilgan miqdorni hisoblash.
            // SERIALIZABLE isolation da PostgreSQL ushbu o'qish va INSERT orasidagi
            // R-W konfliktni aniqlaydi, parallel over-refund ning oldini oladi.
            var alreadyRefunded = await _ledger.GetTotalRefundedAmountAsync(command.OriginalTransactionId, ct);
            var originalAmount  = Math.Abs(originalCharge.Amount);
            var maxRefundable   = originalAmount - alreadyRefunded;

            if (command.Amount > maxRefundable)
                throw new RefundExceedsOriginalAmountException(originalAmount, alreadyRefunded, command.Amount);

            // Accountni kredit qilish (balansni oshirish).
            account.Credit(command.Amount);

            var entry = LedgerEntry.ForRefund(
                accountId:             account.Id,
                refundAmount:          command.Amount,
                currency:              command.Currency,
                externalTransactionId: command.ExternalTransactionId,
                originalTransactionId: command.OriginalTransactionId,
                balanceAfter:          account.Balance);

            await _ledger.AddAsync(entry, ct);

            // SaveChanges ExecuteInTransactionAsync ichida chaqiriladi,
            // shuning uchun entry.Id bu yerda to'ldirilgan bo'ladi.
            result = new RefundResult(
                LedgerEntryId:         entry.Id,
                AccountId:             account.Id,
                RefundedAmount:        command.Amount,
                NewBalance:            account.Balance,
                Currency:              command.Currency,
                OriginalTransactionId: command.OriginalTransactionId,
                ExternalTransactionId: command.ExternalTransactionId,
                CreatedAt:             entry.CreatedAt,
                Idempotent:            false);

        }, isolationLevel: System.Data.IsolationLevel.Serializable, ct: ct);

        return result!;
    }

    private static RefundResult ToIdempotentResult(LedgerEntry entry) =>
        new(
            LedgerEntryId:         entry.Id,
            AccountId:             entry.AccountId,
            RefundedAmount:        entry.Amount,
            NewBalance:            entry.BalanceAfter,
            Currency:              entry.Currency,
            OriginalTransactionId: entry.OriginalTransactionId!,
            ExternalTransactionId: entry.ExternalTransactionId,
            CreatedAt:             entry.CreatedAt,
            Idempotent:            true);
}
