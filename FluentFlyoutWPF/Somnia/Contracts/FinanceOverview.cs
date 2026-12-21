using FluentFlyoutWPF.Somnia.Data.Entities;

namespace FluentFlyoutWPF.Somnia.Contracts;

public sealed record FinanceOverview(
    int Year,
    int Month,
    decimal Income,
    decimal Expense,
    decimal Balance,
    IReadOnlyList<FinanceCategoryOverview> Categories,
    IReadOnlyList<FinanceTransactionOverview> Transactions);

public sealed record FinanceCategoryOverview(
    Guid Id,
    string Name,
    decimal? BudgetLimit,
    decimal Spent);

public sealed record FinanceTransactionOverview(
    Guid Id,
    FinanceTransactionType Type,
    Guid CategoryId,
    string CategoryName,
    decimal Amount,
    string Title,
    DateTime TransactionDate);
