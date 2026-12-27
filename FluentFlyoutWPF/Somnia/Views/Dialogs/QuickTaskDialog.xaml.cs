using System.Windows;
using System.Windows.Markup;
using FluentFlyoutWPF.Somnia.Contracts;
using Wpf.Ui.Controls;

namespace FluentFlyoutWPF.Somnia.Views.Dialogs;

// Ana Sayfa üzerinden tek tıkla görev oluşturmak için tema uyumlu FluentWindow diyalogu.
// Theme-consistent FluentWindow dialog for creating a quick task directly from the Home dashboard.
public partial class QuickTaskDialog : FluentWindow
{
    public QuickTaskDialog()
    {
        Language = XmlLanguage.GetLanguage("tr-TR");
        InitializeComponent();
        Loaded += (_, _) => TitleTextBox.Focus();
    }

    public TaskDraft Draft => new()
    {
        Title = TitleTextBox.Text.Trim(),
        Notes = NotesTextBox.Text.Trim(),
        Category = string.IsNullOrWhiteSpace(CategoryTextBox.Text) ? "Genel" : CategoryTextBox.Text.Trim(),
        Priority = TopPriorityCheckBox.IsChecked == true ? 2 : 1,
        IsTopPriority = TopPriorityCheckBox.IsChecked == true,
        DueAt = DueDatePicker.SelectedDate is DateTime selected
            ? DateTime.SpecifyKind(selected.Date.AddHours(18), DateTimeKind.Local)
            : null
    };

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TitleTextBox.Text))
        {
            TitleTextBox.Focus();
            return;
        }

        DialogResult = true;
    }
}
