using Billing.Domain.Entities;
using Billing.Domain.Exceptions;
using Billing.Domain.Interfaces;

namespace Billing.Application.UseCases.Charge;

public class ChargeService : IChargeService
{
    private readonly IAccountRepository _accounts;
    private readonly ILedgerEntryRepository _ledger;
    private readonly IUnitOfWork _uow;

    public ChargeService(
        IAccountRepository accounts,
        ILedgerEntryRepository ledger,
        IUnitOfWork uow)
    {
        _accounts = accounts;
        _ledger   = ledger;
        _uow      = uow;
    }

    public async Task<ChargeResult> ExecuteAsync(ChargeCommand command, CancellationToken ct = default)
    {
        // ── Tez yo'l idempotency tekshiruvi (transaction tashqarisida) ──────────
        // Haqiqiy takrorlanmalarning odatiy holati uchun transaction ochishdan qochadi.
        var existing = await _ledger.GetByExternalTransactionIdAsync(command.ExternalTransactionId, ct);
        if (existing is not null)
            return ToIdempotentResult(existing);

        // ── Transaksiyali charge ──────────────────────────────────────────────────
        // UoW execution strategy vaqtinchalik nosozliklarda (deadlock lar, ulanish
        // uzilishlari) butun blokni qayta urinadi. Har bir qayta urinishda
        // change tracker tozalanadi, shunda eskirgan holat urinishlar orasida o'tmaydi.
        ChargeResult? result = null;

        await _uow.ExecuteInTransactionAsync(async () =>
        {
            // Yuqoridagi tez yo'l tekshiruvidan ikkita bir xil request ham o'tib
            // ketgan holat (race condition) ni bartaraf etish uchun
            // transaction ichida qayta tekshirish.
            var existingInTx = await _ledger.GetByExternalTransactionIdAsync(command.ExternalTransactionId, ct);
            if (existingInTx is not null)
            {
                result = ToIdempotentResult(existingInTx);
                return;
            }

            // PostgreSQL satr darajasidagi write lock ni olish (SELECT … FOR UPDATE).
            // Bir xil accountga har qanday parallel charge bu transaction
            // commit yoki rollback bo'lguncha bu yerda kutadi.
            var account = await _accounts.GetByIdForUpdateAsync(command.AccountId, ct)
                          ?? throw new AccountNotFoundException(command.AccountId);

            // Agar balans < miqdor bo'lsa InsufficientFundsException otadi.
            account.Debit(command.Amount);

            var entry = LedgerEntry.ForCharge(
                accountId:             command.AccountId,
                chargeAmount:          command.Amount,
                currency:              command.Currency,
                externalTransactionId: command.ExternalTransactionId,
                balanceAfter:          account.Balance);  // idempotent takrorlashlari uchun snapshot

            await _ledger.AddAsync(entry, ct);

            // SaveChanges bu lambda qaytgandan keyin ExecuteInTransactionAsync ichida
            // chaqiriladi, shuning uchun entry.Id natija o'qilishidan oldin tayinlanadi.
            result = new ChargeResult(
                LedgerEntryId:         entry.Id,
                AccountId:             account.Id,
                NewBalance:            account.Balance,
                Currency:              command.Currency,
                ExternalTransactionId: command.ExternalTransactionId,
                CreatedAt:             entry.CreatedAt,
                Idempotent:            false);

        }, ct: ct);

        return result!;
    }

    private static ChargeResult ToIdempotentResult(LedgerEntry entry) =>
        new(
            LedgerEntryId:         entry.Id,
            AccountId:             entry.AccountId,
            NewBalance:            entry.BalanceAfter,
            Currency:              entry.Currency,
            ExternalTransactionId: entry.ExternalTransactionId,
            CreatedAt:             entry.CreatedAt,
            Idempotent:            true);
}
