using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FluentFlyoutWPF.Somnia.Services;

// Yüklü modülleri ve modül kataloğu durumunu SQLite üzerinden yöneten servis. // Service managing installed modules and catalog state via SQLite.
public sealed class OrbitService(IDbContextFactory<SomniaDbContext> dbContextFactory)
{
    // Bir modül yüklendiğinde veya kaldırıldığında sol menü ve ana ekranı bilgilendirir. // Notifies sidebar and home dashboard whenever a module is installed or uninstalled.
    public event Action? ModulesChanged;

    public async Task<OrbitOverview> GetOrbitAsync(CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        List<OrbitModuleEntity> installedModules = await context.OrbitModules
            .Where(module => module.IsInstalled)
            .OrderBy(module => module.OrbitSlot)
            .ThenBy(module => module.Id)
            .ToListAsync(cancellationToken);

        if (installedModules.Any(module => module.OrbitSlot is null))
        {
            throw new InvalidOperationException("Installed modules must have an Orbit slot.");
        }

        OrbitModuleSummary[] summaries = installedModules
            .Select(module => new OrbitModuleSummary(
                module.Id,
                module.Name,
                module.Description,
                module.Icon,
                module.OrbitSlot!.Value))
            .ToArray();

        return new OrbitOverview(SomniaDefaults.MaxOrbitSlots, summaries.Length, summaries);
    }

    public async Task<IReadOnlyList<OrbitCatalogItem>> GetCatalogAsync(
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        List<OrbitModuleEntity> stored = await context.OrbitModules
            .ToListAsync(cancellationToken);

        // Katalog tanımlı sırasını koruyarak canlı modül listesi üretir. // Builds catalog list preserving canonical definition order.
        Dictionary<string, int> orderMap = SomniaModuleCatalog.Definitions
            .Select((def, index) => (def.Id, index))
            .ToDictionary(item => item.Id, item => item.index, StringComparer.OrdinalIgnoreCase);

        return stored
            .OrderBy(module => orderMap.TryGetValue(module.Id, out int idx) ? idx : int.MaxValue)
            .ThenBy(module => module.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(module => new OrbitCatalogItem(
                module.Id,
                module.Name,
                module.Description,
                module.Icon,
                SomniaModuleCatalog.IsAvailable(module.Id),
                module.IsInstalled,
                SomniaModuleCatalog.GetCategory(module.Id)))
            .ToList();
    }

    public async Task SetInstalledAsync(
        string moduleId,
        bool installed,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(moduleId);

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        OrbitModuleEntity? module = await context.OrbitModules
            .SingleOrDefaultAsync(candidate => candidate.Id == moduleId, cancellationToken);
        if (module is null)
        {
            throw new KeyNotFoundException($"Orbit module '{moduleId}' was not found.");
        }

        if (installed && !SomniaModuleCatalog.IsAvailable(moduleId))
        {
            throw new InvalidOperationException($"Module '{moduleId}' is not available for installation.");
        }

        if (module.IsInstalled == installed)
        {
            return;
        }

        if (!installed)
        {
            module.IsInstalled = false;
            module.OrbitSlot = null;
            await context.SaveChangesAsync(cancellationToken);
            ModulesChanged?.Invoke();
            return;
        }

        int[] occupiedSlots = await context.OrbitModules
            .Where(candidate => candidate.IsInstalled && candidate.OrbitSlot.HasValue)
            .Select(candidate => candidate.OrbitSlot!.Value)
            .ToArrayAsync(cancellationToken);
        if (occupiedSlots.Length >= SomniaDefaults.MaxOrbitSlots)
        {
            throw new InvalidOperationException("Orbit has reached its maximum number of slots.");
        }

        HashSet<int> occupied = occupiedSlots.ToHashSet();
        int availableSlot = Enumerable.Range(0, SomniaDefaults.MaxOrbitSlots)
            .First(slot => !occupied.Contains(slot));

        module.IsInstalled = true;
        module.OrbitSlot = availableSlot;
        await context.SaveChangesAsync(cancellationToken);
        ModulesChanged?.Invoke();
    }
}
