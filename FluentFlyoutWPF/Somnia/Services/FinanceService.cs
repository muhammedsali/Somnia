using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FluentFlyoutWPF.Somnia.Services;

public sealed class FinanceService(IDbContextFactory<SomniaDbContext> dbContextFactory)
{
    public async Task<FinanceOverview> GetOverviewAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        if (month is < 1 or > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(month));
        }

        DateTime monthStart = new(year, month, 1);
        DateTime monthEnd = monthStart.AddMonths(1);
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        List<BudgetCategoryEntity> categories = await context.BudgetCategories
            .OrderBy(category => category.DisplayOrder)
            .ThenBy(category => category.Id)
            .ToListAsync(cancellationToken);
        List<FinanceTransactionEntity> transactions = await context.FinanceTransactions
            .Include(transaction => transaction.BudgetCategory)
            .Where(transaction => transaction.TransactionDate >= monthStart &&
                                  transaction.TransactionDate < monthEnd)
            .OrderByDescending(transaction => transaction.TransactionDate)
            .ThenByDescending(transaction => transaction.Id)
            .ToListAsync(cancellationToken);

        decimal income = transactions
            .Where(transaction => transaction.Type == FinanceTransactionType.Income)
            .Sum(transaction => transaction.Amount);
        decimal expense = transactions
            .Where(transaction => transaction.Type == FinanceTransactionType.Expense)
            .Sum(transaction => transaction.Amount);
        Dictionary<int, decimal> spentByCategory = transactions
            .Where(transaction => transaction.Type == FinanceTransactionType.Expense)
            .GroupBy(transaction => transaction.BudgetCategoryId)
            .ToDictionary(group => group.Key, group => group.Sum(transaction => transaction.Amount));

        FinanceCategoryOverview[] categoryOverview = categories
            .Select(category => new FinanceCategoryOverview(
                ToPublicId(category.Id, 0x4643),
                category.Name,
                category.BudgetLimit,
                spentByCategory.GetValueOrDefault(category.Id)))
            .ToArray();
        FinanceTransactionOverview[] transactionOverview = transactions
            .Select(transaction => new FinanceTransactionOverview(
                ToPublicId(transaction.Id, 0x4654),
                transaction.Type,
                ToPublicId(transaction.BudgetCategoryId, 0x4643),
                transaction.BudgetCategory.Name,
                transaction.Amount,
                transaction.Title,
                transaction.TransactionDate))
            .ToArray();

        return new FinanceOverview(
            year,
            month,
            income,
            expense,
            income - expense,
            categoryOverview,
            transactionOverview);
    }

    public async Task<Guid> AddTransactionAsync(
        FinanceTransactionDraft draft,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        if (draft.Amount <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(draft), "Transaction amount must be positive.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(draft.Title);
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        int categoryId = FromPublicId(draft.CategoryId, 0x4643);
        bool categoryExists = await context.BudgetCategories
            .AnyAsync(category => category.Id == categoryId, cancellationToken);
        if (!categoryExists)
        {
            throw new KeyNotFoundException($"Budget category '{categoryId}' was not found.");
        }

        FinanceTransactionEntity transaction = new()
        {
            Type = draft.Type,
            BudgetCategoryId = categoryId,
            Amount = draft.Amount,
            Title = draft.Title.Trim(),
            TransactionDate = draft.TransactionDate
        };
        context.FinanceTransactions.Add(transaction);
        await context.SaveChangesAsync(cancellationToken);
        return ToPublicId(transaction.Id, 0x4654);
    }

    public async Task SetBudgetLimitAsync(
        Guid categoryId,
        decimal limit,
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        int entityId = FromPublicId(categoryId, 0x4643);
        BudgetCategoryEntity category = await context.BudgetCategories.SingleOrDefaultAsync(
                candidate => candidate.Id == entityId,
                cancellationToken)
            ?? throw new KeyNotFoundException($"Budget category '{entityId}' was not found.");
        category.BudgetLimit = limit;
        await context.SaveChangesAsync(cancellationToken);
    }

    // Seçili finans işlemini SQLite veritabanından kalıcı olarak siler. // Permanently removes a finance transaction from SQLite.
    public async Task DeleteTransactionAsync(
        Guid transactionId,
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        int entityId = FromPublicId(transactionId, 0x4654);
        FinanceTransactionEntity? entity = await context.FinanceTransactions.SingleOrDefaultAsync(
            candidate => candidate.Id == entityId,
            cancellationToken);
        if (entity is null)
        {
            return;
        }

        context.FinanceTransactions.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static Guid ToPublicId(int id, short marker) =>
        new(id, marker, 0, new byte[8]);

    private static int FromPublicId(Guid id, short marker)
    {
        byte[] bytes = id.ToByteArray();
        byte[] expected = ToPublicId(1, marker).ToByteArray();
        int entityId = BitConverter.ToInt32(bytes, 0);
        if (id == Guid.Empty || !bytes.Skip(4).SequenceEqual(expected.Skip(4)) || entityId <= 0)
        {
            throw new ArgumentException("The identifier is not a valid Somnia finance identifier.", nameof(id));
        }

        return entityId;
    }
}
