using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.ViewModels;

namespace FluentFlyoutWPF.Somnia.Views.Pages;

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
            TimeOnly dueTime = default;
            bool hasDate = DueDatePicker.SelectedDate is not null;
            bool hasTime = !string.IsNullOrWhiteSpace(DueTimeTextBox.Text);
            if (hasDate != hasTime)
            {
                throw new FormatException("Enter both a due date and a due time, or leave both empty.");
            }

            if (hasDate &&
                !TimeOnly.TryParse(
                    DueTimeTextBox.Text,
                    CultureInfo.CurrentCulture,
                    DateTimeStyles.None,
                    out dueTime))
            {
                throw new FormatException("Enter a valid due time.");
            }

            if (hasDate)
            {
                dueAt = DateTime.SpecifyKind(DueDatePicker.SelectedDate!.Value.Date + dueTime.ToTimeSpan(), DateTimeKind.Local);
            }

            int priority = 0;
            if (!string.IsNullOrWhiteSpace(PriorityTextBox.Text) &&
                !int.TryParse(PriorityTextBox.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out priority))
            {
                throw new FormatException("Enter a valid task priority.");
            }

            await ViewModel.CreateAsync(new TaskDraft
            {
                Title = TitleTextBox.Text,
                Category = CategoryTextBox.Text,
                Priority = priority,
                IsTopPriority = TopPriorityCheckBox.IsChecked == true,
                DueAt = dueAt
            });
            TitleTextBox.Clear();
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

    private void ShowOperationError(Exception exception)
    {
        string details = exception is ArgumentException or FormatException or InvalidOperationException
            ? FindResource("SomniaWorkspaceInvalidInput").ToString()!
            : exception.Message;
        MessageBox.Show(
            Window.GetWindow(this),
            $"{FindResource("SomniaWorkspaceOperationFailed")}{Environment.NewLine}{details}",
            FindResource("SomniaTasksTitle").ToString(),
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
