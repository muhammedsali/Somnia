using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.Services;
using FluentFlyoutWPF.Somnia.ViewModels;

namespace FluentFlyoutWPF.Somnia.Views.Pages;

// Görevler sayfası arka plan kodu. // Code-behind for Tasks page.
public partial class TasksPage : Page
{
    public TasksPage()
    {
        InitializeComponent();
    }

    private TasksViewModel ViewModel => (TasksViewModel)DataContext;

    private async void Filter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: TaskFilter filter })
        {
            return;
        }

        try
        {
            ViewModel.Filter = filter;
            await ViewModel.LoadAsync();
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private async void CreateTask_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            DateTime? dueAt = null;
            bool hasDate = DueDatePicker.SelectedDate is not null;
            bool hasTime = !string.IsNullOrWhiteSpace(DueTimeTextBox.Text);

            if (hasTime && !hasDate)
            {
                throw new FormatException("Saat girdiğinizde bir son tarih de seçin.");
            }

            if (hasDate)
            {
                TimeOnly dueTime = new(18, 0);
                if (hasTime &&
                    !TimeOnly.TryParse(
                        DueTimeTextBox.Text,
                        SomniaFormatters.TurkishCulture,
                        DateTimeStyles.None,
                        out dueTime))
                {
                    throw new FormatException("Geçerli bir saat girin (ör. 18:00).");
                }

                dueAt = DateTime.SpecifyKind(DueDatePicker.SelectedDate!.Value.Date + dueTime.ToTimeSpan(), DateTimeKind.Local);
            }

            int priority = 0;
            if (!string.IsNullOrWhiteSpace(PriorityTextBox.Text) &&
                !int.TryParse(PriorityTextBox.Text, NumberStyles.Integer, SomniaFormatters.TurkishCulture, out priority))
            {
                throw new FormatException("Geçerli bir öncelik sayısı girin.");
            }

            await ViewModel.CreateAsync(new TaskDraft
            {
                Title = TitleTextBox.Text,
                Notes = NotesTextBox.Text,
                Category = CategoryTextBox.Text,
                Priority = priority,
                IsTopPriority = TopPriorityCheckBox.IsChecked == true,
                DueAt = dueAt
            });
            TitleTextBox.Clear();
            NotesTextBox.Clear();
            CategoryTextBox.Clear();
            PriorityTextBox.Clear();
            DueDatePicker.SelectedDate = null;
            DueTimeTextBox.Clear();
            TopPriorityCheckBox.IsChecked = false;
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private async void ToggleCompleted_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: SomniaTaskEntity task })
        {
            return;
        }

        try
        {
            await ViewModel.SetCompletedAsync(task.Id, !task.IsCompleted);
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private async void DeleteTask_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: SomniaTaskEntity task })
        {
            return;
        }

        try
        {
            await ViewModel.DeleteAsync(task.Id);
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private void ShowOperationError(Exception exception)
    {
        string details = exception is ArgumentException or FormatException or InvalidOperationException
            ? exception.Message
            : exception.Message;
        MessageBox.Show(
            Window.GetWindow(this),
            $"{FindResource("SomniaWorkspaceOperationFailed")}{Environment.NewLine}{details}",
            FindResource("SomniaTasksTitle").ToString(),
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
