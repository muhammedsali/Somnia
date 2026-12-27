using FluentFlyoutWPF.Somnia.Contracts;

namespace FluentFlyoutWPF.Somnia.Services.Interfaces;

// Hızlı komutlar ve bağlantılar için servis sözleşmesi. // Service contract for quick commands and links.
public interface IQuickLinksService
{
    Task<IReadOnlyList<QuickLinkSummary>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<int> CreateAsync(QuickLinkDraft draft, CancellationToken cancellationToken = default);

    Task DeleteAsync(int linkId, CancellationToken cancellationToken = default);

    void Launch(string target);
}
