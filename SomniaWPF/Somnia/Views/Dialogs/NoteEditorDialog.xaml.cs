// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using SomniaWPF.Somnia.Contracts;
using Wpf.Ui.Controls;

namespace SomniaWPF.Somnia.Views.Dialogs;

// Not ve kontrol listesi oluşturma / düzenleme diyalogu (renk paleti ve hızlı madde girişli).
// Dialog for creating and editing notes and checklists with quick color swatches and inline item entry.
public partial class NoteEditorDialog : FluentWindow
{
    private readonly ObservableCollection<ChecklistItemEditor> checklistItems = [];
    private readonly bool isChecklist;

    public NoteEditorDialog(
        IReadOnlyList<NoteFolderSummary> folders,
        NoteSummary? note,
        bool isChecklist)
    {
        Language = XmlLanguage.GetLanguage("tr-TR");
        InitializeComponent();
        this.isChecklist = isChecklist;
        FolderComboBox.ItemsSource = folders;
        ChecklistItemsGrid.ItemsSource = checklistItems;
        ChecklistPanel.Visibility = isChecklist ? Visibility.Visible : Visibility.Collapsed;

        if (note is null)
        {
            FolderComboBox.SelectedValue = folders.FirstOrDefault()?.Id;
            ColorTextBox.Text = "#F59E0B";
            return;
        }

        TitleTextBox.Text = note.Title;
        ContentTextBox.Text = note.Content;
        TagTextBox.Text = note.Tag;
        ColorTextBox.Text = string.IsNullOrWhiteSpace(note.Color) ? "#F59E0B" : note.Color;
        FolderComboBox.SelectedValue = note.FolderId;
        foreach (NoteChecklistItemSummary item in note.ChecklistItems.OrderBy(item => item.DisplayOrder))
        {
            checklistItems.Add(new ChecklistItemEditor(item.Text, item.IsChecked));
        }
    }

    public NoteDraft Draft
    {
        get
        {
            ChecklistItemsGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            ChecklistItemsGrid.CommitEdit(DataGridEditingUnit.Row, true);
            return new NoteDraft
            {
                FolderId = FolderComboBox.SelectedValue is Guid folderId ? folderId : null,
                Title = TitleTextBox.Text,
                Content = ContentTextBox.Text,
                Tag = TagTextBox.Text,
                Color = ColorTextBox.Text,
                IsChecklist = isChecklist,
                ChecklistItems = checklistItems
                    .Where(item => !string.IsNullOrWhiteSpace(item.Text))
                    .Select((item, index) => new NoteChecklistItemDraft
                    {
                        Text = item.Text,
                        IsChecked = item.IsChecked,
                        DisplayOrder = index
                    })
                    .ToArray()
            };
        }
    }

    private void ColorSwatch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string hex })
        {
            ColorTextBox.Text = hex;
        }
    }

    private void NewChecklistItemTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            AppendChecklistItem();
        }
    }

    private void AddChecklistItem_Click(object sender, RoutedEventArgs e)
    {
        AppendChecklistItem();
    }

    private void AppendChecklistItem()
    {
        string text = NewChecklistItemTextBox.Text.Trim();
        if (!string.IsNullOrWhiteSpace(text))
        {
            checklistItems.Add(new ChecklistItemEditor(text, false));
            NewChecklistItemTextBox.Clear();
            NewChecklistItemTextBox.Focus();
            return;
        }

        checklistItems.Add(new ChecklistItemEditor(string.Empty, false));
        ChecklistItemsGrid.SelectedIndex = checklistItems.Count - 1;
        ChecklistItemsGrid.ScrollIntoView(ChecklistItemsGrid.SelectedItem);
        ChecklistItemsGrid.BeginEdit();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        // Henüz Enter'a basılmamış madde kutusunda metin varsa kaydetmeden önce ekle.
        // Commit pending checklist input text if user clicks Save without pressing Enter first.
        if (isChecklist && !string.IsNullOrWhiteSpace(NewChecklistItemTextBox.Text))
        {
            checklistItems.Add(new ChecklistItemEditor(NewChecklistItemTextBox.Text.Trim(), false));
            NewChecklistItemTextBox.Clear();
        }

        DialogResult = true;
    }

    private sealed class ChecklistItemEditor(string text, bool isChecked)
    {
        public string Text { get; set; } = text;

        public bool IsChecked { get; set; } = isChecked;
    }
}
