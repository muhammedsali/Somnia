// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.ViewModels;
using SomniaWPF.Somnia.Views.Converters;
using SomniaWPF.Somnia.Views.Dialogs;

namespace SomniaWPF.Somnia.Views.Pages;

// Notlar sayfası etkileşim kodu: hızlı oluşturucu kısayolları, kart renk menüsü, klasör yönetimi ve Keep/Drive köprüsü.
// Code-behind for NotesPage: quick composer shortcuts, inline color picker menu, folder actions, and Keep/Drive bridges.
public partial class NotesPage : Page
{
    public NotesPage()
    {
        InitializeComponent();
    }

    private NotesViewModel? ViewModel => DataContext as NotesViewModel;

    private async void NotesPage_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (ViewModel is null)
        {
            return;
        }

        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.F)
        {
            e.Handled = true;
            SearchTextBox.Focus();
            SearchTextBox.SelectAll();
        }
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.N)
        {
            e.Handled = true;
            await ShowEditorAsync(null, isChecklist: false);
        }
        else if (e.Key == Key.Escape && ViewModel.IsQuickComposerExpanded)
        {
            e.Handled = true;
            ViewModel.CollapseQuickComposer();
        }
    }

    private async void CreateNote_Click(object sender, RoutedEventArgs e) =>
        await ShowEditorAsync(null, isChecklist: false);

    private void CollapsedComposer_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (ViewModel is null || IsInteractiveDescendant(e.OriginalSource as DependencyObject, sender as DependencyObject))
        {
            return;
        }

        ViewModel.ExpandQuickComposer();
        Dispatcher.InvokeAsync(() => QuickContentTextBox.Focus());
    }

    private void OpenQuickChecklist_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (ViewModel is null)
        {
            return;
        }

        ViewModel.OpenQuickChecklist();
        Dispatcher.InvokeAsync(() => QuickChecklistInputTextBox.Focus());
    }

    private async void QuickComposer_KeyDown(object sender, KeyEventArgs e)
    {
        if (ViewModel is null)
        {
            return;
        }

        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.Enter)
        {
            e.Handled = true;
            await ExecuteSafeAsync(() => ViewModel.SaveQuickNoteAsync());
        }
    }

    private void QuickChecklistInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (ViewModel is null || e.Key != Key.Enter)
        {
            return;
        }

        e.Handled = true;
        ViewModel.AddQuickChecklistItem();
    }

    private void DismissStatus_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is not null)
        {
            ViewModel.HasStatusMessage = false;
        }
    }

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
        if (ViewModel is not null)
        {
            await ViewModel.SyncWithGoogleDriveAsync();
        }
    }

    private async void CreateFolder_Click(object sender, RoutedEventArgs e) =>
        await CreateFolderFromInputAsync();

    private async void FolderNameTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            await CreateFolderFromInputAsync();
        }
    }

    private async Task CreateFolderFromInputAsync()
    {
        if (ViewModel is null || string.IsNullOrWhiteSpace(FolderNameTextBox.Text))
        {
            return;
        }

        string name = FolderNameTextBox.Text.Trim();
        await ExecuteSafeAsync(async () =>
        {
            await ViewModel.CreateFolderAsync(name);
            FolderNameTextBox.Clear();
        });
    }

    private async void DeleteFolder_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is null || sender is not FrameworkElement { Tag: NoteFolderNavItem folder })
        {
            return;
        }

        await ExecuteSafeAsync(() => ViewModel.DeleteFolderAsync(folder.Id));
    }

    private void ShowAll_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is null) return;
        ViewModel.SelectedFolderId = null;
        ViewModel.Filter = NotesFilter.All;
    }

    private void ShowPinned_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is null) return;
        ViewModel.SelectedFolderId = null;
        ViewModel.Filter = NotesFilter.Pinned;
    }

    private void ShowArchived_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is null) return;
        ViewModel.SelectedFolderId = null;
        ViewModel.Filter = NotesFilter.Archived;
    }

    private void SelectFolder_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is not null && sender is FrameworkElement { Tag: NoteFolderNavItem folder })
        {
            ViewModel.SelectedFolderId = folder.Id;
            ViewModel.Filter = NotesFilter.All;
        }
    }

    private async void NoteCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        // Kart içindeki butonlara veya onay kutularına tıklandığında düzenleyiciyi açma.
        // Do not open the editor when clicking an interactive button or checkbox inside the card.
        if (IsInteractiveDescendant(e.OriginalSource as DependencyObject, sender as DependencyObject))
        {
            return;
        }

        if (sender is FrameworkElement { Tag: NoteCardItem card })
        {
            await ShowEditorAsync(card.Note, card.HasChecklist);
        }
    }

    private async void ChecklistItem_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (ViewModel is null || sender is not CheckBox { Tag: NoteChecklistItemSummary item } checkBox)
        {
            return;
        }

        NoteSummary? parentNote = FindParentNote(checkBox);
        if (parentNote is null)
        {
            return;
        }

        await ExecuteSafeAsync(() =>
            ViewModel.ToggleChecklistItemAsync(parentNote, item.DisplayOrder, checkBox.IsChecked == true));
    }

    private async void TogglePin_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (ViewModel is not null && sender is FrameworkElement { Tag: NoteSummary note })
        {
            await ExecuteSafeAsync(() =>
                ViewModel.UpdateMetadataAsync(note.Id, new NoteMetadataUpdate { IsPinned = !note.IsPinned }));
        }
    }

    private async void ToggleArchive_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (ViewModel is not null && sender is FrameworkElement { Tag: NoteSummary note })
        {
            await ExecuteSafeAsync(() =>
                ViewModel.UpdateMetadataAsync(note.Id, new NoteMetadataUpdate { IsArchived = !note.IsArchived }));
        }
    }

    private void CopyNote_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (ViewModel is null || sender is not FrameworkElement { Tag: NoteSummary note })
        {
            return;
        }

        try
        {
            string formatted = NotesViewModel.FormatNoteForClipboard(note);
            if (!string.IsNullOrWhiteSpace(formatted))
            {
                Clipboard.SetText(formatted);
                ViewModel.NotifyCopiedToClipboard();
            }
        }
        catch (Exception ex)
        {
            ViewModel.ReportError($"Panoya kopyalanamadı: {ex.Message}");
        }
    }

    private async void DuplicateNote_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (ViewModel is not null && sender is FrameworkElement { Tag: NoteSummary note })
        {
            await ExecuteSafeAsync(() => ViewModel.DuplicateNoteAsync(note.Id));
        }
    }

    private void CardColorPicker_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (ViewModel is null || sender is not FrameworkElement { Tag: NoteSummary note } anchor)
        {
            return;
        }

        // Kart üzerinde anlık 8 renkli hızlı seçim menüsü aç.
        // Open an instant 8-color swatch picker menu right above the clicked card button.
        ContextMenu menu = new()
        {
            PlacementTarget = anchor,
            Placement = PlacementMode.Top
        };

        string currentHex = NoteColorPalette.Normalize(note.Color);
        foreach (NoteColorOption option in NoteColorPalette.Items)
        {
            Brush swatchFill = SomniaHexColorBrushConverter.TryParseColor(option.AccentHex, out Color parsed)
                ? new SolidColorBrush(parsed)
                : (TryFindResource("ControlFillColorSecondaryBrush") as Brush ?? Brushes.SlateGray);

            Ellipse dot = new()
            {
                Width = 14,
                Height = 14,
                Fill = swatchFill,
                Stroke = TryFindResource("TextFillColorSecondaryBrush") as Brush ?? Brushes.Gray,
                StrokeThickness = 0.8
            };

            MenuItem item = new()
            {
                Header = option.Name,
                Icon = dot,
                IsChecked = string.Equals(currentHex, option.AccentHex, StringComparison.OrdinalIgnoreCase)
            };

            string targetHex = option.AccentHex;
            item.Click += async (_, _) =>
                await ExecuteSafeAsync(() => ViewModel.SetNoteColorAsync(note, targetHex));
            menu.Items.Add(item);
        }

        menu.IsOpen = true;
    }

    private async void DeleteNote_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (ViewModel is null || sender is not FrameworkElement { Tag: NoteSummary note })
        {
            return;
        }

        // Silme sonrası üst çubukta tek tıkla "Geri Al" sunulduğu için akışı kesmeden siler.
        // Deletes seamlessly without a blocking dialog; instant Undo is presented in the banner.
        await ExecuteSafeAsync(() => ViewModel.DeleteNoteAsync(note.Id));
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

        await ExecuteSafeAsync(async () =>
        {
            if (note is null)
            {
                await ViewModel.CreateNoteAsync(dialog.Draft);
            }
            else
            {
                await ViewModel.UpdateNoteAsync(note.Id, dialog.Draft);
            }
        });
    }

    private async Task ExecuteSafeAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            ViewModel?.ReportError($"İşlem tamamlanamadı: {ex.Message}");
        }
    }

    private static bool IsInteractiveDescendant(DependencyObject? source, DependencyObject? boundary)
    {
        DependencyObject? current = source;
        while (current is not null && current != boundary)
        {
            if (current is ButtonBase or TextBoxBase or ComboBox or MenuItem)
            {
                return true;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return false;
    }

    private static NoteSummary? FindParentNote(DependencyObject start)
    {
        DependencyObject? current = start;
        while (current is not null)
        {
            if (current is FrameworkElement { Tag: NoteCardItem card })
            {
                return card.Note;
            }

            if (current is FrameworkElement { Tag: NoteSummary note })
            {
                return note;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }
}
