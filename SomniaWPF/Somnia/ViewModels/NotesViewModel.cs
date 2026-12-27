// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Collections.ObjectModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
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

// Notların sıralama ölçütleri. // Sorting options for the notes workspace.
public enum NotesSortMode
{
    UpdatedDesc,
    CreatedDesc,
    TitleAsc
}

// Sıralama açılır kutusu öğesi. // Sort selector option item.
public sealed record NotesSortOption(NotesSortMode Mode, string Label);

// Sol menüdeki klasör satırı sunum modeli (sayaç + seçili durum + silinebilirlik).
// Presentation model for a folder row in the left sidebar (with live count, selection state, and delete eligibility).
public sealed record NoteFolderNavItem(
    Guid Id,
    string Name,
    int NoteCount,
    bool IsSelected,
    bool CanDelete);

// Dinamik etiket (label) filtre rozeti. // Dynamic tag filter chip item.
public sealed record NoteTagChipItem(
    string Name,
    int Count,
    bool IsSelected);

// Hızlı oluşturucu ve düzenleyici için etkileşimli kontrol listesi satırı.
// Interactive checklist row model for the inline quick composer.
public sealed partial class QuickChecklistItem : ObservableObject
{
    public QuickChecklistItem(string text, bool isChecked = false)
    {
        this.text = text;
        this.isChecked = isChecked;
    }

    [ObservableProperty]
    private string text;

    [ObservableProperty]
    private bool isChecked;
}

// Masonry ve Liste görünümlerindeki tek bir not kartı için zengin sunum modeli.
// Rich presentation model wrapping NoteSummary for Masonry and List note cards.
public sealed record NoteCardItem(
    NoteSummary Note,
    string FolderName,
    string DisplayTitle,
    bool HasTitle,
    bool HasContent,
    bool HasChecklist,
    IReadOnlyList<NoteChecklistItemSummary> PreviewChecklistItems,
    int RemainingChecklistCount,
    string RemainingChecklistText,
    string ChecklistProgressText,
    bool IsChecklistAllDone,
    bool HasTag,
    bool HasColor,
    string PinTooltip,
    string ArchiveTooltip)
{
    public Guid Id => Note.Id;
    public string Title => Note.Title;
    public string Content => Note.Content;
    public string Tag => Note.Tag;
    public string Color => Note.Color;
    public bool IsPinned => Note.IsPinned;
    public bool IsArchived => Note.IsArchived;
    public DateTime UpdatedAt => Note.UpdatedAt;
    public bool HasRemainingChecklist => RemainingChecklistCount > 0;
}

// Notlar çalışma alanı ViewModel'i: hızlı not oluşturucu, Masonry/Liste görünümü, etiket/klasör filtreleme,
// kart renk değiştirme, tek tıkla silme geri alma (Undo), Google Keep içe aktarma ve Drive eşitleme.
// ViewModel for the Notes workspace: inline quick composer, Masonry/List views, tag/folder filters,
// card color picker, instant delete Undo, Google Keep Takeout import, and Drive sync.
public partial class NotesViewModel : ObservableObject
{
    private const int MaxCardChecklistPreview = 6;

    private readonly NotesService notesService;
    private readonly IGoogleKeepImportService? keepImportService;
    private readonly IGoogleSyncCoordinator? googleSyncCoordinator;
    private NoteSummary? lastDeletedNote;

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
        ColorOptions = NoteColorPalette.Items;
        SortOptions =
        [
            new(NotesSortMode.UpdatedDesc, "Son güncellenen"),
            new(NotesSortMode.CreatedDesc, "En yeni"),
            new(NotesSortMode.TitleAsc, "Başlığa göre (A-Z)")
        ];
    }

    public IReadOnlyList<NoteColorOption> ColorOptions { get; }

    public IReadOnlyList<NotesSortOption> SortOptions { get; }

    public ObservableCollection<QuickChecklistItem> QuickChecklistItems { get; } = [];

    [ObservableProperty]
    private IReadOnlyList<NoteFolderSummary> folders = [];

    [ObservableProperty]
    private IReadOnlyList<NoteFolderNavItem> folderNavItems = [];

    [ObservableProperty]
    private IReadOnlyList<NoteSummary> notes = [];

    [ObservableProperty]
    private IReadOnlyList<NoteSummary> visibleNotes = [];

    [ObservableProperty]
    private IReadOnlyList<NoteCardItem> pinnedCards = [];

    [ObservableProperty]
    private IReadOnlyList<NoteCardItem> otherCards = [];

    [ObservableProperty]
    private IReadOnlyList<NoteCardItem> allVisibleCards = [];

    [ObservableProperty]
    private IReadOnlyList<NoteTagChipItem> tagChips = [];

    [ObservableProperty]
    private bool hasTagChips;

    [ObservableProperty]
    private bool hasPinnedCards;

    [ObservableProperty]
    private bool hasOtherCards;

    [ObservableProperty]
    private bool showSectionHeaders;

    [ObservableProperty]
    private bool isEmpty;

    [ObservableProperty]
    private bool hasActiveFilters;

    [ObservableProperty]
    private string emptyTitle = "Henüz not yok";

    [ObservableProperty]
    private string emptySubtitle = "Yukarıdaki \"Not alın...\" çubuğundan saniyeler içinde yeni not oluşturun veya Google Keep arşivinizi içe aktarın.";

    [ObservableProperty]
    private string activeHeading = "Tüm Notlar";

    [ObservableProperty]
    private int activeNotesCount;

    [ObservableProperty]
    private int pinnedNotesCount;

    [ObservableProperty]
    private int archivedNotesCount;

    [ObservableProperty]
    private bool isAllFilterActive = true;

    [ObservableProperty]
    private bool isPinnedFilterActive;

    [ObservableProperty]
    private bool isArchivedFilterActive;

    [ObservableProperty]
    private bool isGridView = true;

    public bool IsListView => !IsGridView;

    partial void OnIsGridViewChanged(bool value) => OnPropertyChanged(nameof(IsListView));

    [ObservableProperty]
    private NotesSortMode sortMode = NotesSortMode.UpdatedDesc;

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private string? selectedTag;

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

    [ObservableProperty]
    private bool canUndoDelete;

    // Sayfa içi "Not alın..." hızlı oluşturucu durumları. // Inline "Take a note..." quick composer state.
    [ObservableProperty]
    private bool isQuickComposerExpanded;

    [ObservableProperty]
    private bool quickIsChecklist;

    [ObservableProperty]
    private string quickTitle = string.Empty;

    [ObservableProperty]
    private string quickContent = string.Empty;

    [ObservableProperty]
    private string quickTag = string.Empty;

    [ObservableProperty]
    private string quickColor = NoteColorPalette.DefaultColorHex;

    [ObservableProperty]
    private bool quickIsPinned;

    [ObservableProperty]
    private Guid? quickFolderId;

    [ObservableProperty]
    private string quickChecklistInput = string.Empty;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        NotesWorkspace workspace = await notesService.GetWorkspaceAsync(cancellationToken);
        Folders = workspace.Folders;
        Notes = workspace.Notes;
        if (SelectedFolderId is Guid folderId && Folders.All(folder => folder.Id != folderId))
        {
            SelectedFolderId = null;
        }

        if (QuickFolderId is null || Folders.All(folder => folder.Id != QuickFolderId))
        {
            QuickFolderId = SelectedFolderId ?? Folders.FirstOrDefault()?.Id;
        }

        RefreshWorkspacePresentation();
    }

    public async Task<Guid> CreateFolderAsync(string name, CancellationToken cancellationToken = default)
    {
        int displayOrder = Folders.Count == 0 ? 0 : Folders.Max(folder => folder.DisplayOrder) + 1;
        Guid folderId = await notesService.CreateFolderAsync(
            new NoteFolderDraft { Name = name, DisplayOrder = displayOrder },
            cancellationToken);
        await LoadAsync(cancellationToken);
        SelectedFolderId = folderId;
        Filter = NotesFilter.All;
        SetStatus($"\"{name.Trim()}\" klasörü oluşturuldu.", isError: false);
        return folderId;
    }

    public async Task RenameFolderAsync(Guid folderId, string newName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(newName))
        {
            return;
        }

        await notesService.RenameFolderAsync(folderId, newName, cancellationToken);
        await LoadAsync(cancellationToken);
        SetStatus($"Klasör adı \"{newName.Trim()}\" olarak güncellendi.", isError: false);
    }

    public async Task DeleteFolderAsync(Guid folderId, CancellationToken cancellationToken = default)
    {
        string? folderName = Folders.FirstOrDefault(f => f.Id == folderId)?.Name;
        await notesService.DeleteFolderAsync(folderId, cancellationToken);
        if (SelectedFolderId == folderId)
        {
            SelectedFolderId = null;
        }

        await LoadAsync(cancellationToken);
        SetStatus(
            string.IsNullOrWhiteSpace(folderName)
                ? "Klasör silindi; içindeki notlar varsayılan klasöre taşındı."
                : $"\"{folderName}\" klasörü silindi; notlar güvenle korundu.",
            isError: false);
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
        // Silme öncesi son notu Geri Al (Undo) tamponunda sakla.
        // Cache the note before deletion so the user can restore it with one click.
        NoteSummary? deletedSnapshot = Notes.FirstOrDefault(note => note.Id == noteId);
        await notesService.DeleteNoteAsync(noteId, cancellationToken);
        await LoadAsync(cancellationToken);

        lastDeletedNote = deletedSnapshot;
        CanUndoDelete = deletedSnapshot is not null;
        SetStatus("Not silindi.", isError: false, preserveUndo: true);
    }

    // Son silinen notu tek tıkla tüm içeriği ve kontrol listesiyle geri yükler.
    // Restores the most recently deleted note including checklist items, color, tag, and folder.
    [RelayCommand]
    public async Task UndoDeleteAsync(CancellationToken cancellationToken = default)
    {
        if (lastDeletedNote is null)
        {
            return;
        }

        NoteSummary restore = lastDeletedNote;
        lastDeletedNote = null;
        CanUndoDelete = false;

        Guid? folderId = Folders.Any(folder => folder.Id == restore.FolderId)
            ? restore.FolderId
            : Folders.FirstOrDefault()?.Id;

        NoteDraft draft = new()
        {
            FolderId = folderId,
            Title = restore.Title,
            Content = restore.Content,
            Tag = restore.Tag,
            Color = restore.Color,
            IsPinned = restore.IsPinned,
            IsArchived = restore.IsArchived,
            IsChecklist = restore.ChecklistItems.Count > 0,
            ChecklistItems = restore.ChecklistItems
                .OrderBy(item => item.DisplayOrder)
                .Select((item, index) => new NoteChecklistItemDraft
                {
                    Text = item.Text,
                    IsChecked = item.IsChecked,
                    DisplayOrder = index
                })
                .ToArray()
        };

        await notesService.CreateNoteAsync(draft, cancellationToken);
        await LoadAsync(cancellationToken);
        SetStatus("Silinen not geri yüklendi.", isError: false);
    }

    public async Task DuplicateNoteAsync(Guid noteId, CancellationToken cancellationToken = default)
    {
        await notesService.DuplicateNoteAsync(noteId, cancellationToken);
        await LoadAsync(cancellationToken);
        SetStatus("Notun kopyası oluşturuldu.", isError: false);
    }

    public async Task UpdateMetadataAsync(
        Guid noteId,
        NoteMetadataUpdate update,
        CancellationToken cancellationToken = default)
    {
        await notesService.UpdateMetadataAsync(noteId, update, cancellationToken);
        await LoadAsync(cancellationToken);
    }

    public async Task SetNoteColorAsync(
        NoteSummary note,
        string colorHex,
        CancellationToken cancellationToken = default)
    {
        await notesService.UpdateMetadataAsync(
            note.Id,
            new NoteMetadataUpdate { Color = NoteColorPalette.Normalize(colorHex) },
            cancellationToken);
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

    // --- Hızlı Oluşturucu Komutları / Inline Quick Composer Commands ---

    [RelayCommand]
    public void ExpandQuickComposer()
    {
        QuickFolderId ??= SelectedFolderId ?? Folders.FirstOrDefault()?.Id;
        IsQuickComposerExpanded = true;
    }

    [RelayCommand]
    public void OpenQuickChecklist()
    {
        QuickFolderId ??= SelectedFolderId ?? Folders.FirstOrDefault()?.Id;
        QuickIsChecklist = true;
        IsQuickComposerExpanded = true;
    }

    [RelayCommand]
    public void CollapseQuickComposer()
    {
        ResetQuickComposer();
    }

    [RelayCommand]
    public void ToggleQuickChecklistMode()
    {
        if (!QuickIsChecklist)
        {
            // Metin satırlarını kontrol listesi maddelerine dönüştür. // Convert text lines into checklist rows.
            if (!string.IsNullOrWhiteSpace(QuickContent))
            {
                foreach (string line in QuickContent.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries))
                {
                    string trimmed = line.Trim();
                    if (!string.IsNullOrWhiteSpace(trimmed))
                    {
                        QuickChecklistItems.Add(new QuickChecklistItem(trimmed));
                    }
                }

                QuickContent = string.Empty;
            }

            QuickIsChecklist = true;
        }
        else
        {
            // Kontrol listesini düz metin satırlarına dönüştür. // Convert checklist items back into plain text lines.
            if (QuickChecklistItems.Count > 0)
            {
                QuickContent = string.Join(
                    Environment.NewLine,
                    QuickChecklistItems
                        .Where(item => !string.IsNullOrWhiteSpace(item.Text))
                        .Select(item => item.Text.Trim()));
                QuickChecklistItems.Clear();
            }

            QuickIsChecklist = false;
        }
    }

    [RelayCommand]
    public void ToggleQuickPin() => QuickIsPinned = !QuickIsPinned;

    [RelayCommand]
    public void SelectQuickColor(string? colorHex) =>
        QuickColor = NoteColorPalette.Normalize(colorHex);

    [RelayCommand]
    public void AddQuickChecklistItem()
    {
        string trimmed = QuickChecklistInput.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return;
        }

        QuickChecklistItems.Add(new QuickChecklistItem(trimmed));
        QuickChecklistInput = string.Empty;
    }

    [RelayCommand]
    public void RemoveQuickChecklistItem(QuickChecklistItem? item)
    {
        if (item is not null)
        {
            QuickChecklistItems.Remove(item);
        }
    }

    [RelayCommand]
    public async Task SaveQuickNoteAsync(CancellationToken cancellationToken = default)
    {
        if (QuickIsChecklist && !string.IsNullOrWhiteSpace(QuickChecklistInput))
        {
            QuickChecklistItems.Add(new QuickChecklistItem(QuickChecklistInput.Trim()));
            QuickChecklistInput = string.Empty;
        }

        NoteChecklistItemDraft[] checklistDrafts = QuickIsChecklist
            ? QuickChecklistItems
                .Where(item => !string.IsNullOrWhiteSpace(item.Text))
                .Select((item, idx) => new NoteChecklistItemDraft
                {
                    Text = item.Text.Trim(),
                    IsChecked = item.IsChecked,
                    DisplayOrder = idx
                })
                .ToArray()
            : [];

        bool hasAnything = !string.IsNullOrWhiteSpace(QuickTitle) ||
                           !string.IsNullOrWhiteSpace(QuickContent) ||
                           checklistDrafts.Length > 0;
        if (!hasAnything)
        {
            ResetQuickComposer();
            return;
        }

        NoteDraft draft = new()
        {
            FolderId = QuickFolderId ?? SelectedFolderId ?? Folders.FirstOrDefault()?.Id,
            Title = QuickTitle.Trim(),
            Content = QuickContent,
            Tag = QuickTag.Trim(),
            Color = NoteColorPalette.Normalize(QuickColor),
            IsPinned = QuickIsPinned,
            IsChecklist = QuickIsChecklist && checklistDrafts.Length > 0,
            ChecklistItems = checklistDrafts
        };

        await CreateNoteAsync(draft, cancellationToken);
        ResetQuickComposer();
    }

    // --- Görünüm & Filtre Komutları / View & Filter Commands ---

    [RelayCommand]
    public void SetGridView() => IsGridView = true;

    [RelayCommand]
    public void SetListView() => IsGridView = false;

    [RelayCommand]
    public void SelectTag(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag) || string.Equals(SelectedTag, tag, StringComparison.OrdinalIgnoreCase))
        {
            SelectedTag = null;
        }
        else
        {
            SelectedTag = tag;
        }
    }

    [RelayCommand]
    public void ClearFilters()
    {
        SearchText = string.Empty;
        SelectedTag = null;
        SelectedFolderId = null;
        Filter = NotesFilter.All;
    }

    // Bir notun içeriğini panoya kopyalanacak düzenli metin biçimine çevirir.
    // Formats a note's title, body, and checklist items into clean plain text for clipboard copy.
    public static string FormatNoteForClipboard(NoteSummary note)
    {
        StringBuilder sb = new();
        if (!string.IsNullOrWhiteSpace(note.Title))
        {
            sb.AppendLine(note.Title.Trim());
        }

        if (!string.IsNullOrWhiteSpace(note.Content))
        {
            if (sb.Length > 0) sb.AppendLine();
            sb.AppendLine(note.Content.TrimEnd());
        }

        if (note.ChecklistItems.Count > 0)
        {
            if (sb.Length > 0) sb.AppendLine();
            foreach (NoteChecklistItemSummary item in note.ChecklistItems.OrderBy(i => i.DisplayOrder))
            {
                sb.AppendLine($"{(item.IsChecked ? "[x]" : "[ ]")} {item.Text}");
            }
        }

        return sb.ToString().Trim();
    }

    public void NotifyCopiedToClipboard() =>
        SetStatus("Not içeriği panoya kopyalandı.", isError: false);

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

    public void ReportError(string message) => SetStatus(message, isError: true);

    private void SetStatus(string message, bool isError, bool preserveUndo = false)
    {
        if (!preserveUndo)
        {
            lastDeletedNote = null;
            CanUndoDelete = false;
        }

        StatusMessage = message;
        IsErrorStatus = isError;
        HasStatusMessage = !string.IsNullOrWhiteSpace(message);
    }

    private void ResetQuickComposer()
    {
        IsQuickComposerExpanded = false;
        QuickIsChecklist = false;
        QuickTitle = string.Empty;
        QuickContent = string.Empty;
        QuickTag = string.Empty;
        QuickColor = NoteColorPalette.DefaultColorHex;
        QuickIsPinned = false;
        QuickChecklistInput = string.Empty;
        QuickChecklistItems.Clear();
    }

    partial void OnSearchTextChanged(string value) => RefreshWorkspacePresentation();

    partial void OnSelectedFolderIdChanged(Guid? value)
    {
        if (value is not null)
        {
            QuickFolderId = value;
        }

        RefreshWorkspacePresentation();
    }

    partial void OnFilterChanged(NotesFilter value) => RefreshWorkspacePresentation();

    partial void OnSelectedTagChanged(string? value) => RefreshWorkspacePresentation();

    partial void OnSortModeChanged(NotesSortMode value) => RefreshWorkspacePresentation();

    private void RefreshWorkspacePresentation()
    {
        // Sol menü sayaçları ve aktif filtre durumlarını güncelle.
        // Update sidebar counts and active filter highlights.
        ActiveNotesCount = Notes.Count(note => !note.IsArchived);
        PinnedNotesCount = Notes.Count(note => note.IsPinned && !note.IsArchived);
        ArchivedNotesCount = Notes.Count(note => note.IsArchived);

        IsAllFilterActive = Filter == NotesFilter.All && SelectedFolderId is null;
        IsPinnedFilterActive = Filter == NotesFilter.Pinned && SelectedFolderId is null;
        IsArchivedFilterActive = Filter == NotesFilter.Archived && SelectedFolderId is null;

        Dictionary<Guid, string> folderNames = Folders.ToDictionary(folder => folder.Id, folder => folder.Name);
        bool canDeleteAnyFolder = Folders.Count > 1;
        FolderNavItems = Folders
            .Select(folder => new NoteFolderNavItem(
                folder.Id,
                folder.Name,
                Notes.Count(note => note.FolderId == folder.Id && !note.IsArchived),
                SelectedFolderId == folder.Id,
                canDeleteAnyFolder))
            .ToArray();

        // Aktif görünüm başlığı. // Active section heading.
        if (SelectedFolderId is Guid activeFolderId && folderNames.TryGetValue(activeFolderId, out string? activeFolderName))
        {
            ActiveHeading = activeFolderName;
        }
        else
        {
            ActiveHeading = Filter switch
            {
                NotesFilter.Pinned => "Sabitlenenler",
                NotesFilter.Archived => "Arşivlenen Notlar",
                _ => "Tüm Notlar"
            };
        }

        // Etiket çiplerini aktif (arşivlenmemiş) notlardan dinamik çıkar.
        // Extract unique tag filter chips dynamically from notes in scope.
        Dictionary<string, int> tagCounts = new(StringComparer.OrdinalIgnoreCase);
        foreach (NoteSummary note in Notes.Where(n => Filter == NotesFilter.Archived ? n.IsArchived : !n.IsArchived))
        {
            foreach (string rawTag in SplitTags(note.Tag))
            {
                tagCounts[rawTag] = tagCounts.TryGetValue(rawTag, out int current) ? current + 1 : 1;
            }
        }

        if (SelectedTag is not null && !tagCounts.ContainsKey(SelectedTag))
        {
            SelectedTag = null;
        }

        TagChips = tagCounts
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key, StringComparer.CurrentCultureIgnoreCase)
            .Take(10)
            .Select(pair => new NoteTagChipItem(
                pair.Key,
                pair.Value,
                string.Equals(SelectedTag, pair.Key, StringComparison.OrdinalIgnoreCase)))
            .ToArray();
        HasTagChips = TagChips.Count > 0;

        // Filtreleme: Klasör -> Sekme -> Etiket -> Arama.
        // Filtering pipeline: Folder -> Filter tab -> Tag chip -> Search query.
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

        if (!string.IsNullOrWhiteSpace(SelectedTag))
        {
            string tagFilter = SelectedTag;
            filtered = filtered.Where(note =>
                SplitTags(note.Tag).Any(t => string.Equals(t, tagFilter, StringComparison.OrdinalIgnoreCase)));
        }

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            string query = SearchText.Trim();
            filtered = filtered.Where(note =>
                note.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                note.Content.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                note.Tag.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                note.ChecklistItems.Any(item => item.Text.Contains(query, StringComparison.CurrentCultureIgnoreCase)));
        }

        // Sıralama. // Apply selected sort order.
        IEnumerable<NoteSummary> sorted = SortMode switch
        {
            NotesSortMode.CreatedDesc => filtered
                .OrderByDescending(note => note.IsPinned)
                .ThenByDescending(note => note.CreatedAt),
            NotesSortMode.TitleAsc => filtered
                .OrderByDescending(note => note.IsPinned)
                .ThenBy(note => note.Title, StringComparer.CurrentCultureIgnoreCase),
            _ => filtered
                .OrderByDescending(note => note.IsPinned)
                .ThenByDescending(note => note.UpdatedAt)
        };

        NoteSummary[] visibleArray = sorted.ToArray();
        VisibleNotes = visibleArray;

        NoteCardItem[] cardItems = visibleArray
            .Select(note => BuildCardItem(note, folderNames.GetValueOrDefault(note.FolderId, "Genel")))
            .ToArray();

        AllVisibleCards = cardItems;

        if (Filter == NotesFilter.All)
        {
            PinnedCards = cardItems.Where(card => card.IsPinned).ToArray();
            OtherCards = cardItems.Where(card => !card.IsPinned).ToArray();
        }
        else
        {
            PinnedCards = [];
            OtherCards = cardItems;
        }

        HasPinnedCards = PinnedCards.Count > 0;
        HasOtherCards = OtherCards.Count > 0;
        ShowSectionHeaders = Filter == NotesFilter.All && HasPinnedCards && HasOtherCards;
        IsEmpty = visibleArray.Length == 0;
        HasActiveFilters = !string.IsNullOrWhiteSpace(SearchText) ||
                           !string.IsNullOrWhiteSpace(SelectedTag) ||
                           SelectedFolderId is not null;

        if (HasActiveFilters)
        {
            EmptyTitle = "Eşleşen not bulunamadı";
            EmptySubtitle = "Arama metnini veya aktif etiket/klasör filtrelerini temizleyerek tüm notları görebilirsiniz.";
        }
        else if (Filter == NotesFilter.Pinned)
        {
            EmptyTitle = "Henüz sabitlenmiş not yok";
            EmptySubtitle = "Önemli notların üzerindeki raptiye simgesine tıklayarak onları en üstte sabitleyebilirsiniz.";
        }
        else if (Filter == NotesFilter.Archived)
        {
            EmptyTitle = "Arşiv boş";
            EmptySubtitle = "Artık aktif olmayan ancak saklamak istediğiniz notları arşivleyerek burada tutabilirsiniz.";
        }
        else
        {
            EmptyTitle = "İlk notunuzu oluşturun";
            EmptySubtitle = "Yukarıdaki \"Not alın...\" alanına tıklayıp hemen yazmaya başlayın veya Google Keep yedeğinizi içe aktarın.";
        }
    }

    private static NoteCardItem BuildCardItem(NoteSummary note, string folderName)
    {
        bool hasTitle = !string.IsNullOrWhiteSpace(note.Title);
        bool hasContent = !string.IsNullOrWhiteSpace(note.Content);
        NoteChecklistItemSummary[] orderedItems = note.ChecklistItems
            .OrderBy(item => item.DisplayOrder)
            .ToArray();
        bool hasChecklist = orderedItems.Length > 0;

        // Kart yüksekliğini dengeli tutmak için en fazla 6 kontrol listesi maddesini önizle.
        // Preview up to 6 checklist rows per card to keep Masonry cards balanced.
        NoteChecklistItemSummary[] previewItems = orderedItems.Take(MaxCardChecklistPreview).ToArray();
        int remaining = Math.Max(0, orderedItems.Length - previewItems.Length);
        int checkedCount = orderedItems.Count(item => item.IsChecked);

        string displayTitle = hasTitle
            ? note.Title.Trim()
            : hasChecklist
                ? "Kontrol Listesi"
                : "Başlıksız Not";

        return new NoteCardItem(
            Note: note,
            FolderName: folderName,
            DisplayTitle: displayTitle,
            HasTitle: hasTitle,
            HasContent: hasContent,
            HasChecklist: hasChecklist,
            PreviewChecklistItems: previewItems,
            RemainingChecklistCount: remaining,
            RemainingChecklistText: remaining > 0 ? $"+{remaining} madde daha" : string.Empty,
            ChecklistProgressText: hasChecklist ? $"{checkedCount}/{orderedItems.Length}" : string.Empty,
            IsChecklistAllDone: hasChecklist && checkedCount == orderedItems.Length,
            HasTag: !string.IsNullOrWhiteSpace(note.Tag),
            HasColor: !string.IsNullOrWhiteSpace(note.Color),
            PinTooltip: note.IsPinned ? "Sabitlemeyi kaldır" : "Sabitle",
            ArchiveTooltip: note.IsArchived ? "Arşivden çıkar" : "Arşivle");
    }

    private static IEnumerable<string> SplitTags(string? rawTag)
    {
        if (string.IsNullOrWhiteSpace(rawTag))
        {
            return [];
        }

        return rawTag
            .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Trim())
            .Where(part => part.Length > 0);
    }
}
