using CommunityToolkit.Mvvm.ComponentModel;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Services;

namespace FluentFlyoutWPF.Somnia.ViewModels;

public enum NotesFilter
{
    All,
    Pinned,
    Archived
}

public partial class NotesViewModel(NotesService notesService) : ObservableObject
{
    [ObservableProperty]
    private IReadOnlyList<NoteFolderSummary> folders = [];

    [ObservableProperty]
    private IReadOnlyList<NoteSummary> notes = [];

    [ObservableProperty]
    private IReadOnlyList<NoteSummary> visibleNotes = [];

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private Guid? selectedFolderId;

    [ObservableProperty]
    private NotesFilter filter;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        NotesWorkspace workspace = await notesService.GetWorkspaceAsync(cancellationToken);
        Folders = workspace.Folders;
        Notes = workspace.Notes;
        if (SelectedFolderId is Guid folderId && Folders.All(folder => folder.Id != folderId))
        {
            SelectedFolderId = null;
        }

        RefreshVisibleNotes();
    }

    public async Task<Guid> CreateFolderAsync(string name, CancellationToken cancellationToken = default)
    {
        int displayOrder = Folders.Count == 0 ? 0 : Folders.Max(folder => folder.DisplayOrder) + 1;
        Guid folderId = await notesService.CreateFolderAsync(
            new NoteFolderDraft { Name = name, DisplayOrder = displayOrder },
            cancellationToken);
        await LoadAsync(cancellationToken);
        SelectedFolderId = folderId;
        return folderId;
    }

    public async Task<Guid> CreateNoteAsync(NoteDraft draft, CancellationToken cancellationToken = default)
    {
        Guid noteId = await notesService.CreateNoteAsync(draft, cancellationToken);
        await LoadAsync(cancellationToken);
        return noteId;
    }

    public async Task UpdateNoteAsync(
        Guid noteId,
        NoteDraft draft,
        CancellationToken cancellationToken = default)
    {
        await notesService.UpdateNoteAsync(noteId, draft, cancellationToken);
        await LoadAsync(cancellationToken);
    }

    public async Task DeleteNoteAsync(Guid noteId, CancellationToken cancellationToken = default)
    {
        await notesService.DeleteNoteAsync(noteId, cancellationToken);
        await LoadAsync(cancellationToken);
    }

    public async Task UpdateMetadataAsync(
        Guid noteId,
        NoteMetadataUpdate update,
        CancellationToken cancellationToken = default)
    {
        await notesService.UpdateMetadataAsync(noteId, update, cancellationToken);
        await LoadAsync(cancellationToken);
    }

    partial void OnSearchTextChanged(string value) => RefreshVisibleNotes();

    partial void OnSelectedFolderIdChanged(Guid? value) => RefreshVisibleNotes();

    partial void OnFilterChanged(NotesFilter value) => RefreshVisibleNotes();

    private void RefreshVisibleNotes()
    {
        IEnumerable<NoteSummary> filtered = Notes;
        if (SelectedFolderId is Guid folderId)
        {
            filtered = filtered.Where(note => note.FolderId == folderId);
        }

        filtered = Filter switch
        {
            NotesFilter.Pinned => filtered.Where(note => note.IsPinned && !note.IsArchived),
            NotesFilter.Archived => filtered.Where(note => note.IsArchived),
            _ => filtered.Where(note => !note.IsArchived)
        };

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            string query = SearchText.Trim();
            filtered = filtered.Where(note =>
                note.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                note.Content.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                note.Tag.Contains(query, StringComparison.CurrentCultureIgnoreCase));
        }

        VisibleNotes = filtered.ToArray();
    }
}
