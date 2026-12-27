using System.IO;
using SomniaWPF.Somnia.Data.Entities;
using Microsoft.EntityFrameworkCore;
using NLog;

namespace SomniaWPF.Somnia.Data;

// Somnia SQLite veritabanı geçişlerini ve varsayılan kayıtlarını başlatır. // Initializes Somnia SQLite migrations and default catalog records.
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

        List<OrbitModuleEntity> existingModules = await context.OrbitModules.ToListAsync(cancellationToken);
        Dictionary<string, OrbitModuleEntity> existingMap = existingModules
            .ToDictionary(module => module.Id, StringComparer.OrdinalIgnoreCase);

        // Çalışmayan eski taslak modülleri temizler. // Removes obsolete stub modules that have no working screen.
        List<OrbitModuleEntity> obsoleteModules = existingModules
            .Where(module => !SomniaModuleCatalog.IsAvailable(module.Id))
            .ToList();
        if (obsoleteModules.Count > 0)
        {
            context.OrbitModules.RemoveRange(obsoleteModules);
            await context.SaveChangesAsync(cancellationToken);
        }

        // Mevcut kurulu modüllerin dolu yuvalarını hesapla (yeni eklenen varsayılan modüller çakışmasın).
        // Collect currently occupied orbit slots so newly added default-installed modules never collide on upgrade.
        HashSet<int> occupiedSlots = existingModules
            .Where(module => module.IsInstalled && module.OrbitSlot.HasValue && SomniaModuleCatalog.IsAvailable(module.Id))
            .Select(module => module.OrbitSlot!.Value)
            .ToHashSet();

        // Gerçek modülleri ekler veya güncel açıklama/ikonlarını eşitler. // Inserts missing real modules or refreshes metadata on existing ones.
        foreach (OrbitModuleEntity defaultModule in SomniaModuleCatalog.CreateDefaults())
        {
            if (existingMap.TryGetValue(defaultModule.Id, out OrbitModuleEntity? existing))
            {
                existing.Name = defaultModule.Name;
                existing.Description = defaultModule.Description;
                existing.Icon = defaultModule.Icon;
            }
            else
            {
                if (defaultModule.IsInstalled)
                {
                    if (!defaultModule.OrbitSlot.HasValue || occupiedSlots.Contains(defaultModule.OrbitSlot.Value))
                    {
                        int? freeSlot = Enumerable.Range(0, SomniaDefaults.MaxOrbitSlots)
                            .Cast<int?>()
                            .FirstOrDefault(slot => !occupiedSlots.Contains(slot!.Value));
                        defaultModule.OrbitSlot = freeSlot;
                        defaultModule.IsInstalled = freeSlot.HasValue;
                    }

                    if (defaultModule.OrbitSlot.HasValue)
                    {
                        occupiedSlots.Add(defaultModule.OrbitSlot.Value);
                    }
                }

                context.OrbitModules.Add(defaultModule);
            }
        }

        // İlk kurulumda varsayılan bütçe kategorileri eklenir; eski İngilizce varsayılanlar Türkçeye çevrilir.
        // Seeds default budget categories on first run and localizes legacy English default category names to Turkish.
        List<BudgetCategoryEntity> existingCategories = await context.BudgetCategories.ToListAsync(cancellationToken);
        if (existingCategories.Count == 0)
        {
            context.BudgetCategories.AddRange(SomniaDefaults.CreateBudgetCategories());
        }
        else
        {
            Dictionary<string, string> legacyRenames = new(StringComparer.Ordinal)
            {
                ["Housing"] = "Konut",
                ["Food"] = "Yemek",
                ["Transportation"] = "Ulaşım",
                ["Other"] = "Diğer"
            };
            HashSet<string> existingNames = existingCategories.Select(c => c.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (BudgetCategoryEntity category in existingCategories)
            {
                if (legacyRenames.TryGetValue(category.Name, out string? turkishName) &&
                    !existingNames.Contains(turkishName))
                {
                    category.Name = turkishName;
                    existingNames.Add(turkishName);
                }
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
