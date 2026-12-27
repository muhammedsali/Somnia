using System.IO;
using System.Text;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.Services;
using FluentFlyoutWPF.Somnia.Sync;
using FluentFlyoutWPF.Somnia.Sync.Gateways;
using Google.Apis.Auth.OAuth2.Responses;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FluentFlyout.Tests.Somnia;

// Google OAuth DPAPI güvenliği, RRULE dönüşümü, Markdown codec ve çift yönlü LWW senkronizasyon testleri.
// Tests for DPAPI security, RRULE conversion, Markdown codec, and two-way LWW Google sync services.
public sealed class GoogleSyncTests
{
    [Fact]
    public void RruleConverter_RoundTripsDailyAndWeeklyRules()
    {
        int weekdaysMask = (1 << (int)DayOfWeek.Monday) | (1 << (int)DayOfWeek.Wednesday);
        DateOnly until = new(2026, 12, 31);

        IList<string>? rules = RruleConverter.ToGoogleRecurrence(RecurrenceFrequency.Weekly, 2, weekdaysMask, until);
        Assert.NotNull(rules);
        Assert.Single(rules!);
        Assert.Contains("FREQ=WEEKLY", rules[0], StringComparison.Ordinal);
        Assert.Contains("INTERVAL=2", rules[0], StringComparison.Ordinal);
        Assert.Contains("BYDAY=MO,WE", rules[0], StringComparison.Ordinal);
        Assert.Contains("UNTIL=20261231T235959Z", rules[0], StringComparison.Ordinal);

        (RecurrenceFrequency freq, int interval, int mask, DateOnly? parsedUntil) =
            RruleConverter.FromGoogleRecurrence(rules, DayOfWeek.Monday);

        Assert.Equal(RecurrenceFrequency.Weekly, freq);
        Assert.Equal(2, interval);
        Assert.Equal(weekdaysMask, mask);
        Assert.Equal(until, parsedUntil);
    }

    [Fact]
    public void NoteMarkdownCodec_RoundTripsNoteMetadataAndChecklist()
    {
        DateTime updatedUtc = new(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc);
        NoteEntity note = new()
        {
            Title = "Proje Planı",
            Content = "Önemli mimari detaylar.",
            Tag = "Mimari",
            Color = "#F59E0B",
            IsPinned = true,
            IsArchived = false,
            UpdatedAt = updatedUtc,
            ChecklistItems =
            [
                new NoteChecklistItemEntity { Text = "API kurulumu", IsChecked = true, DisplayOrder = 0 },
                new NoteChecklistItemEntity { Text = "UI testi", IsChecked = false, DisplayOrder = 1 }
            ]
        };

        string markdown = NoteMarkdownCodec.Serialize(note, "İş");
        ParsedDriveNote parsed = NoteMarkdownCodec.Deserialize(markdown, "Fallback", "Genel", DateTime.UtcNow);

        Assert.Equal("Proje Planı", parsed.Title);
        Assert.Equal("İş", parsed.FolderName);
        Assert.Equal("Mimari", parsed.Tag);
        Assert.Equal("#F59E0B", parsed.Color);
        Assert.True(parsed.IsPinned);
        Assert.False(parsed.IsArchived);
        Assert.Equal("Önemli mimari detaylar.", parsed.Content);
        Assert.Equal(2, parsed.ChecklistItems.Count);
        Assert.True(parsed.ChecklistItems[0].IsChecked);
        Assert.False(parsed.ChecklistItems[1].IsChecked);
    }

    [Fact]
    public async Task DpapiStores_EncryptCredentialsAndTokensAtRest()
    {
        using TempWorkspace workspace = new();
        DpapiDataProtectionService dpapi = new();
        GoogleCredentialsRepository repo = new(workspace.DirectoryPath, dpapi);

        string sampleJson = """
            {
              "installed": {
                "client_id": "test-client-123.apps.googleusercontent.com",
                "client_secret": "GOCSPX-super-secret-value"
              }
            }
            """;
        GoogleCredentialsConfig parsed = GoogleCredentialsRepository.ParseClientSecretJson(sampleJson);
        repo.Save(parsed);

        string credFile = Path.Combine(workspace.DirectoryPath, "client-credentials.dpapi");
        Assert.True(File.Exists(credFile));
        string rawDiskBytes = Encoding.UTF8.GetString(File.ReadAllBytes(credFile));
        Assert.DoesNotContain("GOCSPX-super-secret-value", rawDiskBytes, StringComparison.Ordinal);

        GoogleCredentialsConfig? loaded = repo.Load();
        Assert.NotNull(loaded);
        Assert.Equal("test-client-123.apps.googleusercontent.com", loaded!.ClientId);
        Assert.Equal("GOCSPX-super-secret-value", loaded.ClientSecret);

        DpapiGoogleDataStore tokenStore = new(workspace.DirectoryPath, dpapi);
        await tokenStore.StoreAsync("user", new TokenResponse { AccessToken = "tok-abc", RefreshToken = "ref-xyz" });
        TokenResponse retrieved = await tokenStore.GetAsync<TokenResponse>("user");
        Assert.Equal("ref-xyz", retrieved.RefreshToken);

        await tokenStore.ClearAsync();
        Assert.Null(await tokenStore.GetAsync<TokenResponse>("user"));
    }

    [Fact]
    public async Task CalendarSync_PerformsTwoWayLastWriteWinsAndDeletePropagation()
    {
        using TempWorkspace workspace = new();
        CalendarService localService = new(workspace.CreateFactory());
        await localService.CreateAsync(new CalendarEventDraft
        {
            Title = "Yerel Toplantı",
            Description = "Haftalık plan",
            StartDate = new DateOnly(2026, 12, 28),
            StartTime = new TimeOnly(10, 0),
            Duration = TimeSpan.FromHours(1),
            EventType = "Meeting",
            Location = "Ofis",
            Frequency = RecurrenceFrequency.Weekly,
            Interval = 1,
            SelectedWeekdays = [DayOfWeek.Monday]
        });

        DateTime older = new(2026, 12, 27, 10, 0, 0, DateTimeKind.Utc);
        DateTime newer = new(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc);
        await using (SomniaDbContext seedCtx = workspace.CreateFactory().CreateDbContext())
        {
            seedCtx.CalendarEvents.Add(new CalendarEventEntity
            {
                Title = "Eski Başlık",
                StartAt = new DateTime(2026, 12, 29, 14, 0, 0),
                EndAt = new DateTime(2026, 12, 29, 15, 0, 0),
                EventType = "Meeting",
                Location = "Online",
                GoogleEventId = "g-conflict",
                UpdatedAt = older
            });
            seedCtx.CalendarEvents.Add(new CalendarEventEntity
            {
                Title = "Silinecek",
                StartAt = new DateTime(2026, 12, 30, 9, 0, 0),
                EndAt = new DateTime(2026, 12, 30, 10, 0, 0),
                EventType = "Meeting",
                Location = "Ev",
                GoogleEventId = "g-delete",
                UpdatedAt = newer,
                IsDeleted = true
            });
            await seedCtx.SaveChangesAsync();
        }

        FakeCalendarGateway gateway = new(
        [
            new RemoteCalendarEvent("g-conflict", "Google Güncel Başlık", "Detay", "Meet",
                new DateTime(2026, 12, 29, 14, 0, 0), new DateTime(2026, 12, 29, 15, 0, 0), null, newer, false),
            new RemoteCalendarEvent("g-delete", "Silinecek", "", "Ev",
                new DateTime(2026, 12, 30, 9, 0, 0), new DateTime(2026, 12, 30, 10, 0, 0), null, older, false),
            new RemoteCalendarEvent("g-remote-only", "Google'dan Gelen", "Yeni", "İstanbul",
                new DateTime(2026, 12, 31, 16, 0, 0), new DateTime(2026, 12, 31, 17, 0, 0), ["RRULE:FREQ=DAILY;INTERVAL=2"], newer, false)
        ]);

        GoogleCalendarSyncService syncService = new(workspace.CreateFactory());
        ModuleSyncStats stats = await syncService.SyncAsync(gateway);

        Assert.True(stats.Succeeded);
        Assert.Equal(1, stats.PushedCount);
        Assert.Equal(2, stats.PulledCount);
        Assert.Equal(1, stats.DeletedCount);
        Assert.Contains("g-delete", gateway.DeletedIds);
        Assert.Contains(gateway.CreatedEvents, e => e.Title == "Yerel Toplantı" && e.Recurrence is { Count: 1 });

        await using SomniaDbContext verifyCtx = workspace.CreateFactory().CreateDbContext();
        List<CalendarEventEntity> all = await verifyCtx.CalendarEvents.ToListAsync();
        Assert.Equal(3, all.Count);
        Assert.Contains(all, e => e.GoogleEventId == "g-conflict" && e.Title == "Google Güncel Başlık");
        Assert.Contains(all, e => e.GoogleEventId == "g-remote-only" && e.Frequency == RecurrenceFrequency.Daily && e.Interval == 2);
    }

    [Fact]
    public async Task TasksSync_PerformsTwoWayLastWriteWinsAndTracksGoogleTaskId()
    {
        using TempWorkspace workspace = new();
        TasksService localService = new(workspace.CreateFactory());
        await localService.CreateAsync(new TaskDraft
        {
            Title = "Yerel Görev",
            Notes = "Detaylı açıklama",
            Category = "İş"
        });

        DateTime now = DateTime.UtcNow;
        FakeTasksGateway gateway = new(
        [
            new RemoteGoogleTask("gt-1", "@default", "Telefondan Gelen Görev", "Market", true,
                new DateTime(2026, 12, 28, 9, 0, 0), now, false)
        ]);

        GoogleTasksSyncService syncService = new(workspace.CreateFactory());
        ModuleSyncStats stats = await syncService.SyncAsync(gateway);

        Assert.True(stats.Succeeded);
        Assert.Equal(1, stats.PushedCount);
        Assert.Equal(1, stats.PulledCount);

        await using SomniaDbContext ctx = workspace.CreateFactory().CreateDbContext();
        List<SomniaTaskEntity> tasks = await ctx.Tasks.ToListAsync();
        Assert.Equal(2, tasks.Count);
        Assert.All(tasks, task => Assert.False(string.IsNullOrWhiteSpace(task.GoogleTaskId)));
        Assert.Contains(tasks, task => task.Title == "Telefondan Gelen Görev" && task.IsCompleted);
    }

    [Fact]
    public async Task DriveNotesSync_SyncsMarkdownFilesBidirectionally()
    {
        using TempWorkspace workspace = new();
        NotesService notesService = new(workspace.CreateFactory());
        await notesService.CreateNoteAsync(new NoteDraft
        {
            Title = "Somnia Fikirleri",
            Content = "Jarvis arayüzü harika oldu.",
            Tag = "Ürün"
        });

        string remoteMarkdown = """
            ---
            title: Bulut Notu
            folder: Kişisel
            tag: Bulut
            color: #10B981
            pinned: true
            archived: false
            updated_at: 2026-12-27T12:00:00.0000000Z
            ---

            Drive üzerinden oluşturuldu.

            ## Kontrol Listesi
            - [x] İlk madde
            - [ ] İkinci madde
            """;

        FakeDriveGateway gateway = new(
        [
            new RemoteDriveNoteFile("drv-1", "Bulut Notu.md", "Kişisel", remoteMarkdown,
                new DateTime(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc), false)
        ]);

        GoogleDriveNotesSyncService syncService = new(workspace.CreateFactory());
        ModuleSyncStats stats = await syncService.SyncAsync(gateway);

        Assert.True(stats.Succeeded);
        Assert.Equal(1, stats.PushedCount);
        Assert.Equal(1, stats.PulledCount);
        Assert.Single(gateway.CreatedFiles);
        Assert.Contains("Jarvis arayüzü harika oldu.", gateway.CreatedFiles[0].Content, StringComparison.Ordinal);

        NotesWorkspace updatedWorkspace = await notesService.GetWorkspaceAsync();
        Assert.Equal(2, updatedWorkspace.Notes.Count);
        NoteSummary pulled = updatedWorkspace.Notes.Single(n => n.Title == "Bulut Notu");
        Assert.True(pulled.IsPinned);
        Assert.Equal(2, pulled.ChecklistItems.Count);
    }

    private sealed class FakeCalendarGateway(IEnumerable<RemoteCalendarEvent> initial) : IGoogleCalendarGateway
    {
        private readonly List<RemoteCalendarEvent> items = initial.ToList();

        public List<RemoteCalendarEvent> CreatedEvents { get; } = [];

        public List<string> DeletedIds { get; } = [];

        public Task<IReadOnlyList<RemoteCalendarEvent>> ListEventsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RemoteCalendarEvent>>(items.ToArray());

        public Task<RemoteCalendarEvent> CreateEventAsync(RemoteCalendarEvent remoteEvent, CancellationToken cancellationToken = default)
        {
            RemoteCalendarEvent created = remoteEvent with { Id = $"created-{CreatedEvents.Count + 1}", UpdatedAtUtc = DateTime.UtcNow };
            CreatedEvents.Add(created);
            items.Add(created);
            return Task.FromResult(created);
        }

        public Task<RemoteCalendarEvent> UpdateEventAsync(RemoteCalendarEvent remoteEvent, CancellationToken cancellationToken = default) =>
            Task.FromResult(remoteEvent with { UpdatedAtUtc = DateTime.UtcNow });

        public Task DeleteEventAsync(string googleEventId, CancellationToken cancellationToken = default)
        {
            DeletedIds.Add(googleEventId);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeTasksGateway(IEnumerable<RemoteGoogleTask> initial) : IGoogleTasksGateway
    {
        private readonly List<RemoteGoogleTask> items = initial.ToList();

        public Task<IReadOnlyList<RemoteGoogleTask>> ListTasksAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RemoteGoogleTask>>(items.ToArray());

        public Task<RemoteGoogleTask> CreateTaskAsync(RemoteGoogleTask remoteTask, CancellationToken cancellationToken = default)
        {
            RemoteGoogleTask created = remoteTask with { Id = $"gt-created-{items.Count + 1}", UpdatedAtUtc = DateTime.UtcNow };
            items.Add(created);
            return Task.FromResult(created);
        }

        public Task<RemoteGoogleTask> UpdateTaskAsync(RemoteGoogleTask remoteTask, CancellationToken cancellationToken = default) =>
            Task.FromResult(remoteTask with { UpdatedAtUtc = DateTime.UtcNow });

        public Task DeleteTaskAsync(string taskListId, string googleTaskId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class FakeDriveGateway(IEnumerable<RemoteDriveNoteFile> initial) : IGoogleDriveGateway
    {
        private readonly List<RemoteDriveNoteFile> files = initial.ToList();

        public List<RemoteDriveNoteFile> CreatedFiles { get; } = [];

        public Task<string> EnsureNotesRootFolderAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult("root-notlar");

        public Task<string> EnsureSubFolderAsync(string parentFolderId, string folderName, CancellationToken cancellationToken = default) =>
            Task.FromResult($"folder-{folderName}");

        public Task<IReadOnlyList<RemoteDriveNoteFile>> ListNoteFilesAsync(string notesRootFolderId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RemoteDriveNoteFile>>(files.ToArray());

        public Task<RemoteDriveNoteFile> CreateNoteFileAsync(
            string folderId,
            string fileName,
            string folderName,
            string markdownContent,
            CancellationToken cancellationToken = default)
        {
            RemoteDriveNoteFile created = new($"drv-new-{CreatedFiles.Count + 1}", fileName, folderName, markdownContent, DateTime.UtcNow, false);
            CreatedFiles.Add(created);
            files.Add(created);
            return Task.FromResult(created);
        }

        public Task<RemoteDriveNoteFile> UpdateNoteFileAsync(
            string fileId,
            string fileName,
            string folderName,
            string markdownContent,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new RemoteDriveNoteFile(fileId, fileName, folderName, markdownContent, DateTime.UtcNow, false));

        public Task DeleteFileAsync(string fileId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class TempWorkspace : IDisposable
    {
        public TempWorkspace()
        {
            DirectoryPath = Path.Combine(
                Environment.CurrentDirectory,
                ".somnia-test-data",
                Guid.NewGuid().ToString("N"));
            DatabasePath = Path.Combine(DirectoryPath, "somnia.db");
            Directory.CreateDirectory(DirectoryPath);
            new SomniaDatabaseInitializer(
                    SomniaDatabase.CreateFactory(DatabasePath),
                    new SomniaBackupService(DatabasePath))
                .InitializeAsync()
                .GetAwaiter()
                .GetResult();
        }

        public string DirectoryPath { get; }

        public string DatabasePath { get; }

        public IDbContextFactory<SomniaDbContext> CreateFactory() =>
            SomniaDatabase.CreateFactory(DatabasePath);

        public void Dispose()
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(DirectoryPath))
            {
                Directory.Delete(DirectoryPath, recursive: true);
            }
        }
    }
}
