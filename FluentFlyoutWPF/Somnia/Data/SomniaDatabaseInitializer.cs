using System.IO;
using FluentFlyoutWPF.Somnia.Data.Entities;
using Microsoft.EntityFrameworkCore;
using NLog;

namespace FluentFlyoutWPF.Somnia.Data;

public sealed class SomniaDatabaseInitializer(
    IDbContextFactory<SomniaDbContext> contextFactory,
    SomniaBackupService backupService)
{
    private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using SomniaDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);
            string databasePath = context.Database.GetDbConnection().DataSource;
            IEnumerable<string> pendingMigrations = await context.Database.GetPendingMigrationsAsync(cancellationToken);
            if (pendingMigrations.Any() && File.Exists(databasePath))
            {
                await backupService.CreateSafetyCopyAsync(cancellationToken);
            }

            await context.Database.MigrateAsync(cancellationToken);
            await SeedDefaultsAsync(context, cancellationToken);
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Somnia database initialization failed.");
            throw;
        }
    }

    private static async Task SeedDefaultsAsync(SomniaDbContext context, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        HashSet<string> moduleIds = await context.OrbitModules
            .Select(module => module.Id)
            .ToHashSetAsync(cancellationToken);
        foreach (OrbitModuleEntity module in SomniaModuleCatalog.CreateDefaults())
        {
            if (!moduleIds.Contains(module.Id))
            {
                context.OrbitModules.Add(module);
            }
        }

        HashSet<string> categoryNames = await context.BudgetCategories
            .Select(category => category.Name)
            .ToHashSetAsync(cancellationToken);
        foreach (BudgetCategoryEntity category in SomniaDefaults.CreateBudgetCategories())
        {
            if (!categoryNames.Contains(category.Name))
            {
                context.BudgetCategories.Add(category);
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
