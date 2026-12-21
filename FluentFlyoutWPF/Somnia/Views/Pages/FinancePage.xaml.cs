using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.ViewModels;

namespace FluentFlyoutWPF.Somnia.Views.Pages;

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
            if (!decimal.TryParse(
                    AmountTextBox.Text,
                    NumberStyles.Number,
                    CultureInfo.CurrentCulture,
                    out decimal amount) ||
                amount <= 0m)
            {
                throw new FormatException("Enter a positive transaction amount.");
            }

            if (CategoryComboBox.SelectedValue is not Guid categoryId ||
                TypeComboBox.SelectedItem is not ComboBoxItem { Tag: FinanceTransactionType type } ||
                TransactionDatePicker.SelectedDate is not DateTime transactionDate)
            {
                throw new InvalidOperationException("Select a category, transaction type, and date.");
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

    private async void SaveBudget_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!decimal.TryParse(
                    ViewModel.BudgetLimitText,
                    NumberStyles.Number,
                    CultureInfo.CurrentCulture,
                    out decimal limit) ||
                limit < 0m)
            {
                throw new FormatException("Enter a non-negative budget limit.");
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

    private void ShowOperationError(Exception exception)
    {
        string details = exception is ArgumentException or FormatException or InvalidOperationException
            ? FindResource("SomniaWorkspaceInvalidInput").ToString()!
            : exception.Message;
        MessageBox.Show(
            Window.GetWindow(this),
            $"{FindResource("SomniaWorkspaceOperationFailed")}{Environment.NewLine}{details}",
            FindResource("SomniaFinanceTitle").ToString(),
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
