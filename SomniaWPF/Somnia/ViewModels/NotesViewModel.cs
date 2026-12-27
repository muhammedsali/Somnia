// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Services;
using SomniaWPF.Somnia.Services.Interfaces;
using SomniaWPF.Somnia.Sync.Interfaces;

namespace SomniaWPF.Somnia.ViewModels;

public enum NotesFilter
{
    All,
    Pinned,
    Archived
}

// Notlar sayfasının durum, filtreleme, kontrol listesi, Google Keep içe aktarma ve Drive eşitleme ViewModel'i.
// ViewModel for the Notes workspace handling filters, checklists, Google Keep Takeout imports, and Drive sync.
public partial class NotesViewModel : ObservableObject
{
    private readonly NotesService notesService;
    private readonly IGoogleKeepImportService? keepImportService;
    private readonly IGoogleSyncCoordinator? googleSyncCoordinator;

    public NotesViewModel(NotesService notesService)
        : this(notesService, keepImportService: null, googleSyncCoordinator: null)
    {
    }

    public NotesViewModel(
        NotesService notesService,
        IGoogleKeepImportService? keepImportService,
        IGoogleSyncCoordinator? googleSyncCoordinator)
    {
        this.notesService = notesService;
        this.keepImportService = keepImportService;
        this.googleSyncCoordinator = googleSyncCoordinator;
    }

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

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private bool hasStatusMessage;

    [ObservableProperty]
    private bool isErrorStatus;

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
        SetStatus("Not kaydedildi.", isError: false);
        return noteId;
    }

    public async Task UpdateNoteAsync(
        Guid noteId,
        NoteDraft draft,
        CancellationToken cancellationToken = default)
    {
        await notesService.UpdateNoteAsync(noteId, draft, cancellationToken);
        await LoadAsync(cancellationToken);
        SetStatus("Not güncellendi.", isError: false);
    }

    public async Task DeleteNoteAsync(Guid noteId, CancellationToken cancellationToken = default)
    {
        await notesService.DeleteNoteAsync(noteId, cancellationToken);
        await LoadAsync(cancellationToken);
        SetStatus("Not silindi.", isError: false);
    }

    public async Task UpdateMetadataAsync(
        Guid noteId,
        NoteMetadataUpdate update,
        CancellationToken cancellationToken = default)
    {
        await notesService.UpdateMetadataAsync(noteId, update, cancellationToken);
        await LoadAsync(cancellationToken);
    }

    // Kart üzerinden tek tıkla kontrol listesi maddesinin tamamlanma durumunu değiştirir.
    // Toggles a checklist item's completion state directly from a note card.
    public async Task ToggleChecklistItemAsync(
        NoteSummary note,
        int displayOrder,
        bool isChecked,
        CancellationToken cancellationToken = default)
    {
        NoteChecklistItemDraft[] updatedItems = note.ChecklistItems
            .OrderBy(item => item.DisplayOrder)
            .Select((item, idx) => new NoteChecklistItemDraft
            {
                Text = item.Text,
                IsChecked = item.DisplayOrder == displayOrder ? isChecked : item.IsChecked,
                DisplayOrder = idx
            })
            .ToArray();

        NoteDraft draft = new()
        {
            FolderId = note.FolderId,
            Title = note.Title,
            Content = note.Content,
            Tag = note.Tag,
            Color = note.Color,
            IsChecklist = true,
            ChecklistItems = updatedItems
        };

        await notesService.UpdateNoteAsync(note.Id, draft, cancellationToken);
        await LoadAsync(cancellationToken);
    }

    // Google Keep Takeout (.zip veya .json dosyaları) içe aktarır.
    // Imports Google Keep notes from a Takeout .zip archive or selected .json files.
    public async Task ImportGoogleKeepAsync(
        IReadOnlyList<string> filePaths,
        CancellationToken cancellationToken = default)
    {
        if (keepImportService is null || filePaths.Count == 0)
        {
            return;
        }

        IsBusy = true;
        try
        {
            GoogleKeepImportReport report = filePaths.Count == 1 &&
                                            filePaths[0].EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
                ? await keepImportService.ImportFromZipAsync(filePaths[0], cancellationToken)
                : await keepImportService.ImportFromJsonFilesAsync(filePaths, cancellationToken);

            await LoadAsync(cancellationToken);

            int totalAffected = report.ImportedCount + report.UpdatedCount;
            if (totalAffected == 0)
            {
                SetStatus(
                    "Seçilen dosyada içe aktarılacak Google Keep notu bulunamadı (Takeout içindeki Keep .zip veya .json dosyalarını seçin).",
                    isError: true);
            }
            else
            {
                SetStatus(
                    $"Google Keep aktarımı tamamlandı: {report.ImportedCount} yeni not eklendi, {report.UpdatedCount} not güncellendi" +
                    (report.CreatedFoldersCount > 0 ? $", {report.CreatedFoldersCount} klasör oluşturuldu." : "."),
                    isError: false);
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Google Keep içe aktarma hatası: {ex.Message}", isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Google Drive (Somnia/Notlar) ile çift yönlü senkronizasyon başlatır.
    // Runs bidirectional sync with Google Drive (Somnia/Notlar) and refreshes notes.
    public async Task SyncWithGoogleDriveAsync(CancellationToken cancellationToken = default)
    {
        if (googleSyncCoordinator is null)
        {
            SetStatus("Google senkronizasyon servisi hazır değil.", isError: true);
            return;
        }

        IsBusy = true;
        try
        {
            GoogleSyncReport report = await googleSyncCoordinator.SyncNowAsync(cancellationToken);
            await LoadAsync(cancellationToken);
            SetStatus(report.SummaryMessage, isError: !report.OverallSuccess);
        }
        catch (Exception ex)
        {
            SetStatus($"Google Drive eşitleme hatası: {ex.Message}", isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void SetStatus(string message, bool isError)
    {
        StatusMessage = message;
        IsErrorStatus = isError;
        HasStatusMessage = !string.IsNullOrWhiteSpace(message);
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
                note.Tag.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                note.ChecklistItems.Any(item => item.Text.Contains(query, StringComparison.CurrentCultureIgnoreCase)));
        }

        VisibleNotes = filtered.ToArray();
    }
}
