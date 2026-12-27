using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.Services;
using FluentFlyoutWPF.Somnia.ViewModels;

namespace FluentFlyoutWPF.Somnia.Views.Pages;

// Finans sayfası arka plan kodu; tr-TR tutar ayrıştırma ve işlem yönetimini sağlar.
// Code-behind for Finance page with tr-TR decimal parsing and transaction actions.
public partial class FinancePage : Page
{
    public FinancePage()
    {
        InitializeComponent();
        TransactionDatePicker.SelectedDate = DateTime.Today;
    }

    private FinanceViewModel ViewModel => (FinanceViewModel)DataContext;

    private async void PreviousMonth_Click(object sender, RoutedEventArgs e) =>
        await MoveMonthAsync(-1);

    private async void NextMonth_Click(object sender, RoutedEventArgs e) =>
        await MoveMonthAsync(1);

    private void BudgetCategory_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox { SelectedItem: FinanceCategoryOverview category })
        {
            ViewModel.SelectCategory(category);
        }
    }

    private async void AddTransaction_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!TryParseTurkishDecimal(AmountTextBox.Text, out decimal amount) || amount <= 0m)
            {
                throw new FormatException("Pozitif bir tutar girin (ör. 250 veya 125,50).");
            }

            if (CategoryComboBox.SelectedValue is not Guid categoryId ||
                TypeComboBox.SelectedItem is not ComboBoxItem { Tag: FinanceTransactionType type } ||
                TransactionDatePicker.SelectedDate is not DateTime transactionDate)
            {
                throw new InvalidOperationException("Kategori, işlem türü ve tarih seçin.");
            }

            await ViewModel.AddTransactionAsync(new FinanceTransactionDraft
            {
                Type = type,
                CategoryId = categoryId,
                Amount = amount,
                Title = TitleTextBox.Text,
                TransactionDate = DateTime.SpecifyKind(transactionDate, DateTimeKind.Local)
            });
            TitleTextBox.Clear();
            AmountTextBox.Clear();
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private async void DeleteTransaction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: FinanceTransactionOverview transaction })
        {
            return;
        }

        try
        {
            await ViewModel.DeleteTransactionAsync(transaction.Id);
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private async void SaveBudget_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!TryParseTurkishDecimal(ViewModel.BudgetLimitText, out decimal limit) || limit < 0m)
            {
                throw new FormatException("Geçerli bir bütçe limiti girin.");
            }

            await ViewModel.SetBudgetLimitAsync(limit);
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private async Task MoveMonthAsync(int offset)
    {
        try
        {
            await ViewModel.MoveMonthAsync(offset);
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private static bool TryParseTurkishDecimal(string? raw, out decimal value)
    {
        string cleaned = (raw ?? string.Empty).Replace("₺", string.Empty).Trim();
        return decimal.TryParse(cleaned, NumberStyles.Number, SomniaFormatters.TurkishCulture, out value) ||
               decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }

    private void ShowOperationError(Exception exception)
    {
        MessageBox.Show(
            Window.GetWindow(this),
            $"{FindResource("SomniaWorkspaceOperationFailed")}{Environment.NewLine}{exception.Message}",
            FindResource("SomniaFinanceTitle").ToString(),
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
