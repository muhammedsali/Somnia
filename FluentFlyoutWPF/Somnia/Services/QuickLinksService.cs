using System.Diagnostics;
using System.IO;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FluentFlyoutWPF.Somnia.Services;

// Hızlı komutlar, klasör ve bağlantı kısayollarını yöneten servis. // Service managing quick commands, folders, and web link shortcuts.
public sealed class QuickLinksService(IDbContextFactory<SomniaDbContext> dbContextFactory) : IQuickLinksService
{
    public async Task<IReadOnlyList<QuickLinkSummary>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await context.QuickLinks
            .OrderBy(link => link.DisplayOrder)
            .ThenBy(link => link.Id)
            .Select(link => new QuickLinkSummary(
                link.Id,
                link.Title,
                link.Target,
                link.Category,
                link.Icon,
                link.DisplayOrder))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<int> CreateAsync(QuickLinkDraft draft, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.Title);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.Target);

        string normalizedTarget = ValidateAndNormalizeTarget(draft.Target);
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        int nextOrder = await context.QuickLinks.AnyAsync(cancellationToken)
            ? await context.QuickLinks.MaxAsync(link => link.DisplayOrder, cancellationToken) + 1
            : 0;

        QuickLinkEntity entity = new()
        {
            Title = draft.Title.Trim(),
            Target = normalizedTarget,
            Category = string.IsNullOrWhiteSpace(draft.Category) ? "Genel" : draft.Category.Trim(),
            Icon = string.IsNullOrWhiteSpace(draft.Icon) ? "Link" : draft.Icon.Trim(),
            DisplayOrder = nextOrder,
            CreatedAt = DateTime.UtcNow
        };
        context.QuickLinks.Add(entity);
        await context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task DeleteAsync(int linkId, CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        QuickLinkEntity? entity = await context.QuickLinks
            .SingleOrDefaultAsync(link => link.Id == linkId, cancellationToken);
        if (entity is null)
        {
            return;
        }

        context.QuickLinks.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    public void Launch(string target)
    {
        string normalized = ValidateAndNormalizeTarget(target);
        ProcessStartInfo startInfo = new(normalized)
        {
            UseShellExecute = true
        };
        Process.Start(startInfo);
    }

    // Hedefin güvenli bir URI (http/https/ms-settings) veya geçerli bir yerel dosya/klasör yolu olduğunu doğrular.
    // Validates that the target is a safe URI (http/https/ms-settings) or a valid local file/folder path.
    internal static string ValidateAndNormalizeTarget(string rawTarget)
    {
        string trimmed = rawTarget.Trim();
        if (trimmed.Length == 0 || trimmed.Any(char.IsControl))
        {
            throw new ArgumentException("Geçerli bir hedef URL, dosya veya klasör yolu girin.", nameof(rawTarget));
        }

        if (Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri))
        {
            if (uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
                uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
                uri.Scheme.Equals("ms-settings", StringComparison.OrdinalIgnoreCase) ||
                uri.IsFile)
            {
                return trimmed;
            }
        }

        // Yerel dosya/klasör veya sistem yolu kontrolü. // Local file/folder or Windows path validation.
        if (Path.IsPathRooted(trimmed) || File.Exists(trimmed) || Directory.Exists(trimmed))
        {
            return trimmed;
        }

        throw new ArgumentException("Hedef geçerli bir web adresi veya yerel dosya/klasör yolu olmalıdır.", nameof(rawTarget));
    }
}
