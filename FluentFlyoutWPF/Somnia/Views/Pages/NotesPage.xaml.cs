using System.Windows;
using System.Windows.Controls;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.ViewModels;
using FluentFlyoutWPF.Somnia.Views.Dialogs;

namespace FluentFlyoutWPF.Somnia.Views.Pages;

public partial class NotesPage : Page
{
    public NotesPage()
    {
        InitializeComponent();
    }

    private NotesViewModel ViewModel => (NotesViewModel)DataContext;

    private async void CreateNote_Click(object sender, RoutedEventArgs e) =>
        await ShowEditorAsync(null, isChecklist: false);

    private async void CreateChecklist_Click(object sender, RoutedEventArgs e) =>
        await ShowEditorAsync(null, isChecklist: true);

    private async void CreateFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.CreateFolderAsync(FolderNameTextBox.Text);
            FolderNameTextBox.Clear();
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private void ShowAll_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SelectedFolderId = null;
        ViewModel.Filter = NotesFilter.All;
    }

    private void ShowPinned_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SelectedFolderId = null;
        ViewModel.Filter = NotesFilter.Pinned;
    }

    private void ShowArchived_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SelectedFolderId = null;
        ViewModel.Filter = NotesFilter.Archived;
    }

    private void SelectFolder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: NoteFolderSummary folder })
        {
            ViewModel.SelectedFolderId = folder.Id;
            ViewModel.Filter = NotesFilter.All;
        }
    }

    private async void EditNote_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: NoteSummary note })
        {
            await ShowEditorAsync(note, note.ChecklistItems.Count > 0);
        }
    }

    private async void EditSelectedNote(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is DataGrid { SelectedItem: NoteSummary note })
        {
            await ShowEditorAsync(note, note.ChecklistItems.Count > 0);
        }
    }

    private async void TogglePin_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: NoteSummary note })
        {
            await UpdateMetadataAsync(note, new NoteMetadataUpdate { IsPinned = !note.IsPinned });
        }
    }

    private async void ToggleArchive_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: NoteSummary note })
        {
            await UpdateMetadataAsync(note, new NoteMetadataUpdate { IsArchived = !note.IsArchived });
        }
    }

    private async void DeleteNote_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: NoteSummary note })
        {
            return;
        }

        string confirmation = FindResource("SomniaNotesDeleteConfirm").ToString()!;
        MessageBoxResult result = MessageBox.Show(
            Window.GetWindow(this),
            confirmation,
            FindResource("SomniaNotesTitle").ToString(),
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await ViewModel.DeleteNoteAsync(note.Id);
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private async Task ShowEditorAsync(NoteSummary? note, bool isChecklist)
    {
        NoteEditorDialog dialog = new(ViewModel.Folders, note, isChecklist)
        {
            Owner = Window.GetWindow(this)
        };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            if (note is null)
            {
                await ViewModel.CreateNoteAsync(dialog.Draft);
            }
            else
            {
                await ViewModel.UpdateNoteAsync(note.Id, dialog.Draft);
            }
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private async Task UpdateMetadataAsync(NoteSummary note, NoteMetadataUpdate update)
    {
        try
        {
            await ViewModel.UpdateMetadataAsync(note.Id, update);
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private void ShowOperationError(Exception exception)
    {
        string message = FindResource("SomniaNotesOperationFailed").ToString()!;
        MessageBox.Show(
            Window.GetWindow(this),
            $"{message}{Environment.NewLine}{exception.Message}",
            FindResource("SomniaNotesTitle").ToString(),
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
