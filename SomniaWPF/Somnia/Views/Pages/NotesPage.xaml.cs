// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.ViewModels;
using SomniaWPF.Somnia.Views.Dialogs;

namespace SomniaWPF.Somnia.Views.Pages;

// Notlar sayfasının etkileşim, Google Keep içe aktarma ve Drive eşitleme olay yöneticisi.
// Code-behind for NotesPage interactions, Google Keep Takeout import, and Drive sync triggers.
public partial class NotesPage : Page
{
    public NotesPage()
    {
        InitializeComponent();
    }

    private NotesViewModel? ViewModel => DataContext as NotesViewModel;

    private async void CreateNote_Click(object sender, RoutedEventArgs e) =>
        await ShowEditorAsync(null, isChecklist: false);

    private async void CreateChecklist_Click(object sender, RoutedEventArgs e) =>
        await ShowEditorAsync(null, isChecklist: true);

    private async void ImportKeep_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is null)
        {
            return;
        }

        OpenFileDialog dialog = new()
        {
            Title = "Google Keep (Takeout) Arşivi veya JSON Notları Seçin",
            Filter = "Google Keep Dışa Aktarımı (*.zip;*.json)|*.zip;*.json|Takeout ZIP Arşivi (*.zip)|*.zip|Keep JSON Dosyaları (*.json)|*.json|Tüm Dosyalar (*.*)|*.*",
            Multiselect = true
        };

        if (dialog.ShowDialog(Window.GetWindow(this)) != true || dialog.FileNames.Length == 0)
        {
            return;
        }

        await ViewModel.ImportGoogleKeepAsync(dialog.FileNames);
    }

    private async void SyncDrive_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is null)
        {
            return;
        }

        await ViewModel.SyncWithGoogleDriveAsync();
    }

    private async void CreateFolder_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is null || string.IsNullOrWhiteSpace(FolderNameTextBox.Text))
        {
            return;
        }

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
        if (ViewModel is null)
        {
            return;
        }

        ViewModel.SelectedFolderId = null;
        ViewModel.Filter = NotesFilter.All;
    }

    private void ShowPinned_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is null)
        {
            return;
        }

        ViewModel.SelectedFolderId = null;
        ViewModel.Filter = NotesFilter.Pinned;
    }

    private void ShowArchived_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is null)
        {
            return;
        }

        ViewModel.SelectedFolderId = null;
        ViewModel.Filter = NotesFilter.Archived;
    }

    private void SelectFolder_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is not null && sender is FrameworkElement { DataContext: NoteFolderSummary folder })
        {
            ViewModel.SelectedFolderId = folder.Id;
            ViewModel.Filter = NotesFilter.All;
        }
    }

    private async void NoteCard_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { Tag: NoteSummary note })
        {
            await ShowEditorAsync(note, note.ChecklistItems.Count > 0);
        }
    }

    private async void EditNote_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: NoteSummary note })
        {
            await ShowEditorAsync(note, note.ChecklistItems.Count > 0);
        }
    }

    private async void EditSelectedNote(object sender, MouseButtonEventArgs e)
    {
        if (sender is DataGrid { SelectedItem: NoteSummary note })
        {
            await ShowEditorAsync(note, note.ChecklistItems.Count > 0);
        }
    }

    private async void ChecklistItem_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is null || sender is not CheckBox { Tag: NoteChecklistItemSummary item } checkBox)
        {
            return;
        }

        NoteSummary? parentNote = FindParentNote(checkBox);
        if (parentNote is null)
        {
            return;
        }

        try
        {
            await ViewModel.ToggleChecklistItemAsync(parentNote, item.DisplayOrder, checkBox.IsChecked == true);
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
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
        if (ViewModel is null || sender is not FrameworkElement { Tag: NoteSummary note })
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
        if (ViewModel is null)
        {
            return;
        }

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
        if (ViewModel is null)
        {
            return;
        }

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

    private static NoteSummary? FindParentNote(DependencyObject start)
    {
        DependencyObject? current = start;
        while (current is not null)
        {
            if (current is FrameworkElement { Tag: NoteSummary note })
            {
                return note;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }
}
