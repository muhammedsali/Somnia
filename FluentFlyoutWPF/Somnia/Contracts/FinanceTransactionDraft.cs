using FluentFlyoutWPF.Somnia.Data.Entities;

namespace FluentFlyoutWPF.Somnia.Contracts;

public sealed class FinanceTransactionDraft
{
    public FinanceTransactionType Type { get; init; }

    public Guid CategoryId { get; init; }

    public decimal Amount { get; init; }

    public string Title { get; init; } = string.Empty;

    public DateTime TransactionDate { get; init; }
}
