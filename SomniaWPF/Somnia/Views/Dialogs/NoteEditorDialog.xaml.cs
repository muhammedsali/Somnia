// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.ViewModels;
using SomniaWPF.Somnia.Views.Converters;
using Wpf.Ui.Controls;

namespace SomniaWPF.Somnia.Views.Dialogs;

// Modern not ve etkileşimli kontrol listesi düzenleyici diyalogu (metin <-> liste dönüşümü, canlı renk önizleme ve Ctrl+S).
// Modern note & interactive checklist editor dialog (live text <-> checklist toggle, color tint preview, and Ctrl+S).
public partial class NoteEditorDialog : FluentWindow
{
    private readonly ObservableCollection<QuickChecklistItem> checklistItems = [];
    private bool isChecklist;
    private bool isPinned;
    private bool isArchived;

    public NoteEditorDialog(
        IReadOnlyList<NoteFolderSummary> folders,
        NoteSummary? note,
        bool isChecklist)
    {
        Language = XmlLanguage.GetLanguage("tr-TR");
        InitializeComponent();

        this.isChecklist = isChecklist;
        FolderComboBox.ItemsSource = folders;
        ColorSwatchesControl.ItemsSource = NoteColorPalette.Items;
        ChecklistItemsControl.ItemsSource = checklistItems;

        if (note is null)
        {
            FolderComboBox.SelectedValue = folders.FirstOrDefault()?.Id;
            ColorTextBox.Text = NoteColorPalette.DefaultColorHex;
        }
        else
        {
            TitleTextBox.Text = note.Title;
            ContentTextBox.Text = note.Content;
            TagTextBox.Text = note.Tag;
            ColorTextBox.Text = NoteColorPalette.Normalize(note.Color);
            FolderComboBox.SelectedValue = note.FolderId;
            isPinned = note.IsPinned;
            isArchived = note.IsArchived;
            foreach (NoteChecklistItemSummary item in note.ChecklistItems.OrderBy(item => item.DisplayOrder))
            {
                checklistItems.Add(new QuickChecklistItem(item.Text, item.IsChecked));
            }
        }

        UpdateChecklistModeUi();
        UpdatePinButtonUi();
        ApplySurfaceTint(ColorTextBox.Text);
        UpdateMetrics();

        Loaded += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(TitleTextBox.Text))
            {
                TitleTextBox.Focus();
            }
            else if (this.isChecklist)
            {
                NewChecklistItemTextBox.Focus();
            }
            else
            {
                ContentTextBox.Focus();
                ContentTextBox.CaretIndex = ContentTextBox.Text.Length;
            }
        };
    }

    public NoteDraft Draft =>
        new()
        {
            FolderId = FolderComboBox.SelectedValue is Guid folderId ? folderId : null,
            Title = TitleTextBox.Text,
            Content = ContentTextBox.Text,
            Tag = TagTextBox.Text,
            Color = NoteColorPalette.Normalize(ColorTextBox.Text),
            IsPinned = isPinned,
            IsArchived = isArchived,
            IsChecklist = isChecklist,
            ChecklistItems = isChecklist
                ? checklistItems
                    .Where(item => !string.IsNullOrWhiteSpace(item.Text))
                    .Select((item, index) => new NoteChecklistItemDraft
                    {
                        Text = item.Text.Trim(),
                        IsChecked = item.IsChecked,
                        DisplayOrder = index
                    })
                    .ToArray()
                : []
        };

    private void NoteEditorDialog_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.S)
        {
            e.Handled = true;
            CommitAndClose();
        }
    }

    private void PinToggle_Click(object sender, RoutedEventArgs e)
    {
        isPinned = !isPinned;
        UpdatePinButtonUi();
    }

    private void ToggleChecklistMode_Click(object sender, RoutedEventArgs e)
    {
        if (!isChecklist)
        {
            // Metin satırlarını kontrol listesi maddelerine aktar. // Convert non-empty text lines into checklist items.
            if (!string.IsNullOrWhiteSpace(ContentTextBox.Text))
            {
                foreach (string line in ContentTextBox.Text.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries))
                {
                    string trimmed = line.Trim();
                    if (!string.IsNullOrWhiteSpace(trimmed))
                    {
                        checklistItems.Add(new QuickChecklistItem(trimmed));
                    }
                }

                ContentTextBox.Clear();
            }

            isChecklist = true;
        }
        else
        {
            // Kontrol listesi maddelerini metne geri birleştir. // Convert checklist items back to plain lines.
            if (checklistItems.Count > 0)
            {
                string joined = string.Join(
                    Environment.NewLine,
                    checklistItems
                        .Where(item => !string.IsNullOrWhiteSpace(item.Text))
                        .Select(item => item.Text.Trim()));
                ContentTextBox.Text = string.IsNullOrWhiteSpace(ContentTextBox.Text)
                    ? joined
                    : $"{ContentTextBox.Text.TrimEnd()}{Environment.NewLine}{joined}";
                checklistItems.Clear();
            }

            isChecklist = false;
        }

        UpdateChecklistModeUi();
        UpdateMetrics();
    }

    private void ColorSwatch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string hex })
        {
            ColorTextBox.Text = hex;
            ApplySurfaceTint(hex);
        }
    }

    private void ColorTextBox_TextChanged(object sender, TextChangedEventArgs e) =>
        ApplySurfaceTint(ColorTextBox.Text);

    private void NewChecklistItemTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            AppendChecklistItem();
        }
    }

    private void AddChecklistItem_Click(object sender, RoutedEventArgs e) =>
        AppendChecklistItem();

    private void RemoveChecklistItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: QuickChecklistItem item })
        {
            checklistItems.Remove(item);
            UpdateMetrics();
        }
    }

    private void ChecklistRowCheck_Changed(object sender, RoutedEventArgs e) =>
        UpdateMetrics();

    private void EditorText_Changed(object sender, TextChangedEventArgs e) =>
        UpdateMetrics();

    private void AppendChecklistItem()
    {
        string text = NewChecklistItemTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        checklistItems.Add(new QuickChecklistItem(text));
        NewChecklistItemTextBox.Clear();
        NewChecklistItemTextBox.Focus();
        UpdateMetrics();
    }

    private void Save_Click(object sender, RoutedEventArgs e) =>
        CommitAndClose();

    private void CommitAndClose()
    {
        if (isChecklist && !string.IsNullOrWhiteSpace(NewChecklistItemTextBox.Text))
        {
            checklistItems.Add(new QuickChecklistItem(NewChecklistItemTextBox.Text.Trim()));
            NewChecklistItemTextBox.Clear();
        }

        DialogResult = true;
    }

    private void UpdateChecklistModeUi()
    {
        ChecklistPanel.Visibility = isChecklist ? Visibility.Visible : Visibility.Collapsed;
        ContentPanel.Visibility = isChecklist ? Visibility.Collapsed : Visibility.Visible;
        ChecklistModeButton.Content = isChecklist ? "Düz Metin" : "Kontrol Listesi";
    }

    private void UpdatePinButtonUi()
    {
        PinToggleButton.ToolTip = isPinned ? "Sabitlemeyi kaldır" : "Sabitle";
        if (isPinned)
        {
            PinToggleButton.SetResourceReference(BackgroundProperty, "SomniaAccentNotesTintBrush");
            PinToggleButton.SetResourceReference(ForegroundProperty, "SomniaAccentNotesBrush");
        }
        else
        {
            PinToggleButton.ClearValue(BackgroundProperty);
            PinToggleButton.ClearValue(ForegroundProperty);
        }
    }

    private void ApplySurfaceTint(string? hex)
    {
        if (SomniaHexColorBrushConverter.TryParseColor(hex, out Color color))
        {
            SolidColorBrush bg = new(Color.FromArgb(0x20, color.R, color.G, color.B));
            bg.Freeze();
            SolidColorBrush border = new(Color.FromArgb(0x70, color.R, color.G, color.B));
            border.Freeze();
            EditorSurfaceBorder.Background = bg;
            EditorSurfaceBorder.BorderBrush = border;
        }
        else
        {
            EditorSurfaceBorder.SetResourceReference(Border.BackgroundProperty, "CardBackgroundFillColorDefaultBrush");
            EditorSurfaceBorder.SetResourceReference(Border.BorderBrushProperty, "CardStrokeColorDefaultBrush");
        }
    }

    private void UpdateMetrics()
    {
        if (isChecklist)
        {
            int total = checklistItems.Count(item => !string.IsNullOrWhiteSpace(item.Text));
            int completed = checklistItems.Count(item => !string.IsNullOrWhiteSpace(item.Text) && item.IsChecked);
            MetricsTextBlock.Text = $"{completed}/{total} madde tamamlandı • Ctrl+S kaydet";
        }
        else
        {
            int chars = ContentTextBox.Text.Length;
            int words = ContentTextBox.Text.Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Length;
            MetricsTextBlock.Text = $"{words} kelime • {chars} karakter • Ctrl+S kaydet";
        }
    }
}
