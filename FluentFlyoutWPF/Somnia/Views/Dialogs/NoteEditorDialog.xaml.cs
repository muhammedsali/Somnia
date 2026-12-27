using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using FluentFlyoutWPF.Somnia.Contracts;
using Wpf.Ui.Controls;

namespace FluentFlyoutWPF.Somnia.Views.Dialogs;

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
            return;
        }

        TitleTextBox.Text = note.Title;
        ContentTextBox.Text = note.Content;
        TagTextBox.Text = note.Tag;
        ColorTextBox.Text = note.Color;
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

    private void AddChecklistItem_Click(object sender, RoutedEventArgs e)
    {
        checklistItems.Add(new ChecklistItemEditor(string.Empty, false));
        ChecklistItemsGrid.SelectedIndex = checklistItems.Count - 1;
        ChecklistItemsGrid.ScrollIntoView(ChecklistItemsGrid.SelectedItem);
        ChecklistItemsGrid.BeginEdit();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private sealed class ChecklistItemEditor(string text, bool isChecked)
    {
        public string Text { get; set; } = text;

        public bool IsChecked { get; set; } = isChecked;
    }
}
