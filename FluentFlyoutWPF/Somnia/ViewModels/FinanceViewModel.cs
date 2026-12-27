using CommunityToolkit.Mvvm.ComponentModel;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Services;

namespace FluentFlyoutWPF.Somnia.ViewModels;

// Finans sayfası ViewModel'i: Türkçe ay başlığı, ₺ özetleri, işlem ekleme/silme ve bütçe limitleri.
// Finance page ViewModel with Turkish month label, ₺ summaries, transaction CRUD, and budget limits.
public partial class FinanceViewModel(FinanceService financeService) : ObservableObject
{
    [ObservableProperty]
    private FinanceOverview? overview;

    [ObservableProperty]
    private FinanceCategoryOverview? selectedCategory;

    [ObservableProperty]
    private string budgetLimitText = string.Empty;

    [ObservableProperty]
    private string monthDisplay = string.Empty;

    private DateOnly selectedMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        MonthDisplay = SomniaFormatters.FormatMonthYear(selectedMonth.Year, selectedMonth.Month);
        Overview = await financeService.GetOverviewAsync(
            selectedMonth.Year,
            selectedMonth.Month,
            cancellationToken);
        if (SelectedCategory is null)
        {
            SelectCategory(Overview.Categories.FirstOrDefault());
        }
        else
        {
            SelectCategory(Overview.Categories.FirstOrDefault(category => category.Id == SelectedCategory.Id));
        }
    }

    public async Task MoveMonthAsync(int offset, CancellationToken cancellationToken = default)
    {
        selectedMonth = selectedMonth.AddMonths(offset);
        await LoadAsync(cancellationToken);
    }

    public void SelectCategory(FinanceCategoryOverview? category)
    {
        SelectedCategory = category;
        BudgetLimitText = category?.BudgetLimit?.ToString("0.##", SomniaFormatters.TurkishCulture)
            ?? string.Empty;
    }

    public async Task AddTransactionAsync(
        FinanceTransactionDraft draft,
        CancellationToken cancellationToken = default)
    {
        await financeService.AddTransactionAsync(draft, cancellationToken);
        await LoadAsync(cancellationToken);
    }

    public async Task DeleteTransactionAsync(
        Guid transactionId,
        CancellationToken cancellationToken = default)
    {
        await financeService.DeleteTransactionAsync(transactionId, cancellationToken);
        await LoadAsync(cancellationToken);
    }

    public async Task SetBudgetLimitAsync(
        decimal limit,
        CancellationToken cancellationToken = default)
    {
        if (SelectedCategory is null)
        {
            throw new InvalidOperationException("Select a budget category.");
        }

        await financeService.SetBudgetLimitAsync(SelectedCategory.Id, limit, cancellationToken);
        await LoadAsync(cancellationToken);
    }
}
