using System.IO;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FluentFlyout.Tests.Somnia;

public sealed class FinanceServiceTests
{
    [Fact]
    public async Task AddTransactionAsync_UsesDecimalAndPersists()
    {
        using DatabaseWorkspace workspace = new();
        FinanceService service = workspace.CreateService();
        FinanceOverview emptyOverview = await service.GetOverviewAsync(2026, 12);
        Guid categoryId = emptyOverview.Categories.Single(category => category.Name == "Food").Id;
        DateTime transactionDate = new(2026, 12, 21, 14, 30, 0, DateTimeKind.Local);

        Guid transactionId = await service.AddTransactionAsync(new FinanceTransactionDraft
        {
            Type = FinanceTransactionType.Expense,
            CategoryId = categoryId,
            Amount = 12.34m,
            Title = "Lunch",
            TransactionDate = transactionDate
        });

        using SomniaDbContext context = workspace.CreateFactory().CreateDbContext();
        FinanceTransactionEntity transaction = await context.FinanceTransactions
            .Include(candidate => candidate.BudgetCategory)
            .SingleAsync();
        Assert.Equal(12.34m, transaction.Amount);
        Assert.Equal("Lunch", transaction.Title);
        Assert.Equal(transactionDate, transaction.TransactionDate);
        Assert.Equal("Food", transaction.BudgetCategory.Name);
        FinanceOverview overview = await service.GetOverviewAsync(2026, 12);
        Assert.Equal(transactionId, Assert.Single(overview.Transactions).Id);
    }

    [Fact]
    public async Task AddTransactionAsync_RejectsNonPositiveAmount()
    {
        using DatabaseWorkspace workspace = new();
        FinanceService service = workspace.CreateService();
        Guid categoryId = (await service.GetOverviewAsync(2026, 12)).Categories
            .Single(category => category.Name == "Food")
            .Id;

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.AddTransactionAsync(
            new FinanceTransactionDraft
            {
                Type = FinanceTransactionType.Expense,
                CategoryId = categoryId,
                Amount = 0m,
                Title = "Invalid",
                TransactionDate = new DateTime(2026, 12, 21)
            }));

        using SomniaDbContext context = workspace.CreateFactory().CreateDbContext();
        Assert.Empty(await context.FinanceTransactions.ToArrayAsync());
    }

    [Fact]
    public async Task GetOverviewAsync_DerivesIncomeExpenseAndBalanceForRequestedMonth()
    {
        using DatabaseWorkspace workspace = new();
        FinanceService service = workspace.CreateService();
        IReadOnlyList<FinanceCategoryOverview> categories =
            (await service.GetOverviewAsync(2026, 12)).Categories;
        Guid foodId = categories.Single(category => category.Name == "Food").Id;
        Guid housingId = categories.Single(category => category.Name == "Housing").Id;
        await service.AddTransactionAsync(new FinanceTransactionDraft
        {
            Type = FinanceTransactionType.Income,
            CategoryId = foodId,
            Amount = 100.25m,
            Title = "Pay",
            TransactionDate = new DateTime(2026, 12, 2)
        });
        await service.AddTransactionAsync(new FinanceTransactionDraft
        {
            Type = FinanceTransactionType.Expense,
            CategoryId = foodId,
            Amount = 12.10m,
            Title = "Groceries",
            TransactionDate = new DateTime(2026, 12, 3)
        });
        await service.AddTransactionAsync(new FinanceTransactionDraft
        {
            Type = FinanceTransactionType.Expense,
            CategoryId = housingId,
            Amount = 30m,
            Title = "Rent",
            TransactionDate = new DateTime(2026, 11, 30)
        });

        FinanceOverview overview = await service.GetOverviewAsync(2026, 12);

        Assert.Equal(100.25m, overview.Income);
        Assert.Equal(12.10m, overview.Expense);
        Assert.Equal(88.15m, overview.Balance);
        Assert.Equal(12.10m, overview.Categories.Single(category => category.Name == "Food").Spent);
        Assert.DoesNotContain(overview.Transactions, transaction => transaction.Title == "Rent");
    }

    [Fact]
    public async Task SetBudgetLimitAsync_PersistsCategoryLimit()
    {
        using DatabaseWorkspace workspace = new();
        FinanceService service = workspace.CreateService();
        Guid categoryId = (await service.GetOverviewAsync(2026, 12)).Categories
            .Single(category => category.Name == "Food")
            .Id;

        await service.SetBudgetLimitAsync(categoryId, 425.75m);

        Assert.Equal(
            425.75m,
            (await service.GetOverviewAsync(2026, 12)).Categories
                .Single(category => category.Name == "Food")
                .BudgetLimit);
    }

    private sealed class DatabaseWorkspace : IDisposable
    {
        public DatabaseWorkspace()
        {
            DirectoryPath = Path.Combine(
                Environment.CurrentDirectory,
                ".somnia-test-data",
                Guid.NewGuid().ToString("N"));
            DatabasePath = Path.Combine(DirectoryPath, "somnia.db");
            Directory.CreateDirectory(DirectoryPath);
            using SomniaDbContext context = CreateFactory().CreateDbContext();
            context.Database.EnsureCreated();
            context.BudgetCategories.AddRange(
                new BudgetCategoryEntity { Name = "Food", DisplayOrder = 0 },
                new BudgetCategoryEntity { Name = "Housing", DisplayOrder = 1 });
            context.SaveChanges();
        }

        private string DirectoryPath { get; }

        private string DatabasePath { get; }

        public IDbContextFactory<SomniaDbContext> CreateFactory() =>
            SomniaDatabase.CreateFactory(DatabasePath);

        public FinanceService CreateService() => new(CreateFactory());

        public void Dispose()
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(DirectoryPath))
            {
                Directory.Delete(DirectoryPath, recursive: true);
            }
        }
    }
}
