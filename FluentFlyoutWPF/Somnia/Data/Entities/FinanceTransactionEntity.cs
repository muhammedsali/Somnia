namespace FluentFlyoutWPF.Somnia.Data.Entities;

public enum FinanceTransactionType
{
    Income,
    Expense
}

public sealed class FinanceTransactionEntity
{
    public int Id { get; set; }

    public FinanceTransactionType Type { get; set; }

    public int BudgetCategoryId { get; set; }

    public BudgetCategoryEntity BudgetCategory { get; set; } = null!;

    public decimal Amount { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateTime TransactionDate { get; set; }
}
