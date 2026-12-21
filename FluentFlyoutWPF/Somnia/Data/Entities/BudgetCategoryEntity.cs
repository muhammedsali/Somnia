namespace FluentFlyoutWPF.Somnia.Data.Entities;

public sealed class BudgetCategoryEntity
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal? BudgetLimit { get; set; }

    public int DisplayOrder { get; set; }

    public ICollection<FinanceTransactionEntity> Transactions { get; set; } = new List<FinanceTransactionEntity>();
}
