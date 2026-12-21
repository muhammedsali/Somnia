using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Services;
using Microsoft.EntityFrameworkCore;

namespace FluentFlyoutWPF.Somnia;

public sealed class SomniaRuntime
{
    public SomniaRuntime(IDbContextFactory<SomniaDbContext> dbContextFactory)
        : this(dbContextFactory, CreateBackupService(dbContextFactory))
    {
    }

    private SomniaRuntime(
        IDbContextFactory<SomniaDbContext> dbContextFactory,
        SomniaBackupService backupService)
    {
        DbContextFactory = dbContextFactory;
        BackupService = backupService;
        OrbitService = new OrbitService(dbContextFactory);
        NotesService = new NotesService(dbContextFactory);
        TasksService = new TasksService(dbContextFactory);
        CalendarService = new CalendarService(dbContextFactory);
        FinanceService = new FinanceService(dbContextFactory);
        WaterService = new WaterService(dbContextFactory);
    }

    public IDbContextFactory<SomniaDbContext> DbContextFactory { get; }

    public SomniaBackupService BackupService { get; }

    public OrbitService OrbitService { get; }

    public NotesService NotesService { get; }

    public TasksService TasksService { get; }

    public CalendarService CalendarService { get; }

    public FinanceService FinanceService { get; }

    public WaterService WaterService { get; }

    public static async Task<SomniaRuntime> CreateAsync(CancellationToken cancellationToken = default)
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string databasePath = SomniaDatabase.GetDatabasePath(localAppData);
        IDbContextFactory<SomniaDbContext> contextFactory = SomniaDatabase.CreateFactory(databasePath);
        SomniaBackupService backupService = new(databasePath);
        SomniaDatabaseInitializer initializer = new(contextFactory, backupService);
        await initializer.InitializeAsync(cancellationToken);
        return new SomniaRuntime(contextFactory, backupService);
    }

    private static SomniaBackupService CreateBackupService(IDbContextFactory<SomniaDbContext> factory)
    {
        using SomniaDbContext context = factory.CreateDbContext();
        return new SomniaBackupService(context.Database.GetDbConnection().DataSource);
    }
}
