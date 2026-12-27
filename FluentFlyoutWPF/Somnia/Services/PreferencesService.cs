using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FluentFlyoutWPF.Somnia.Services;

// SQLite SomniaPreferences tablosu üzerinde anahtar-değer ayar yönetimi sağlar. // Manages key-value settings persisted in SQLite SomniaPreferences table.
public sealed class PreferencesService(IDbContextFactory<SomniaDbContext> dbContextFactory) : IPreferencesService
{
    public async Task<string?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        SomniaPreferenceEntity? entity = await context.SomniaPreferences
            .AsNoTracking()
            .SingleOrDefaultAsync(preference => preference.Key == key, cancellationToken);
        return entity?.Value;
    }

    public async Task SetAsync(string key, string value, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(value);

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        SomniaPreferenceEntity? entity = await context.SomniaPreferences
            .SingleOrDefaultAsync(preference => preference.Key == key, cancellationToken);
        if (entity is null)
        {
            context.SomniaPreferences.Add(new SomniaPreferenceEntity
            {
                Key = key,
                Value = value
            });
        }
        else
        {
            entity.Value = value;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        SomniaPreferenceEntity? entity = await context.SomniaPreferences
            .SingleOrDefaultAsync(preference => preference.Key == key, cancellationToken);
        if (entity is not null)
        {
            context.SomniaPreferences.Remove(entity);
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
