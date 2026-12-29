using System.IO;
using SomniaWPF.Somnia.Data;
using SomniaWPF.Somnia.Services;
using SomniaWPF.Somnia.Services.Interfaces;
using SomniaWPF.Somnia.Sync;
using SomniaWPF.Somnia.Sync.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace SomniaWPF.Somnia;

// Somnia çalışma zamanı servis konteyneri. // Somnia runtime service container.
public sealed class SomniaRuntime
{
    public SomniaRuntime(IDbContextFactory<SomniaDbContext> dbContextFactory)
        : this(dbContextFactory, CreateBackupService(dbContextFactory), GetDefaultGoogleAuthDirectory(dbContextFactory))
    {
    }

    private SomniaRuntime(
        IDbContextFactory<SomniaDbContext> dbContextFactory,
        SomniaBackupService backupService,
        string googleAuthDirectory)
    {
        DbContextFactory = dbContextFactory;
        BackupService = backupService;
        PreferencesService = new PreferencesService(dbContextFactory);
        OrbitService = new OrbitService(dbContextFactory);
        NotesService = new NotesService(dbContextFactory);
        GoogleKeepImportService = new GoogleKeepImportService(dbContextFactory);
        TasksService = new TasksService(dbContextFactory);
        CalendarService = new CalendarService(dbContextFactory);
        FinanceService = new FinanceService(dbContextFactory);
        WaterService = new WaterService(dbContextFactory);
        FocusService = new FocusService(dbContextFactory);
        HabitsService = new HabitsService(dbContextFactory);
        QuickLinksService = new QuickLinksService(dbContextFactory);
        PrayerTimesService = Services.PrayerTimesService.Shared;
        PrayerTrackingService = new PrayerTrackingService(dbContextFactory, new PrayerAnalyticsCalculator());

        IDataProtectionService protectionService = new DpapiDataProtectionService();
        GoogleAuthService = new GoogleAuthService(PreferencesService, googleAuthDirectory, protectionService);
        GoogleSyncCoordinator = new GoogleSyncCoordinator(GoogleAuthService, dbContextFactory);
    }

    public IDbContextFactory<SomniaDbContext> DbContextFactory { get; }

    public SomniaBackupService BackupService { get; }

    public IPreferencesService PreferencesService { get; }

    public OrbitService OrbitService { get; }

    public NotesService NotesService { get; }

    public IGoogleKeepImportService GoogleKeepImportService { get; }

    public TasksService TasksService { get; }

    public CalendarService CalendarService { get; }

    public FinanceService FinanceService { get; }

    public WaterService WaterService { get; }

    public IFocusService FocusService { get; }

    public IHabitsService HabitsService { get; }

    public IQuickLinksService QuickLinksService { get; }

    // Ezan vakitleri servisi (görev çubuğu ile paylaşılan tek kaynak). // Prayer times service shared with the taskbar widget.
    public IPrayerTimesService PrayerTimesService { get; }

    // 5 vakit namaz takibi, istatistik ve kaza defteri servisi. // Daily 5-prayer tracking, analytics, and Qaza ledger service.
    public IPrayerTrackingService PrayerTrackingService { get; }

    public IGoogleAuthService GoogleAuthService { get; }

    public IGoogleSyncCoordinator GoogleSyncCoordinator { get; }

    public static async Task<SomniaRuntime> CreateAsync(CancellationToken cancellationToken = default)
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string databasePath = SomniaDatabase.GetDatabasePath(localAppData);
        string googleAuthDir = Path.Combine(localAppData, "Somnia", "google-auth");
        IDbContextFactory<SomniaDbContext> contextFactory = SomniaDatabase.CreateFactory(databasePath);
        SomniaBackupService backupService = new(databasePath);
        SomniaDatabaseInitializer initializer = new(contextFactory, backupService);
        await initializer.InitializeAsync(cancellationToken);
        return new SomniaRuntime(contextFactory, backupService, googleAuthDir);
    }

    private static SomniaBackupService CreateBackupService(IDbContextFactory<SomniaDbContext> factory)
    {
        using SomniaDbContext context = factory.CreateDbContext();
        return new SomniaBackupService(context.Database.GetDbConnection().DataSource);
    }

    private static string GetDefaultGoogleAuthDirectory(IDbContextFactory<SomniaDbContext> factory)
    {
        using SomniaDbContext context = factory.CreateDbContext();
        string dbPath = context.Database.GetDbConnection().DataSource;
        string? dir = Path.GetDirectoryName(Path.GetFullPath(dbPath));
        return Path.Combine(dir ?? Environment.CurrentDirectory, "google-auth");
    }
}
