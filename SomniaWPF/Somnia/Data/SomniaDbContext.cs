using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace SomniaWPF.Somnia.Data;

// Somnia EF Core SQLite veritabanı bağlamı. // Somnia EF Core SQLite database context.
public sealed class SomniaDbContext(DbContextOptions<SomniaDbContext> options) : DbContext(options)
{
    public DbSet<OrbitModuleEntity> OrbitModules => Set<OrbitModuleEntity>();

    public DbSet<NoteFolderEntity> NoteFolders => Set<NoteFolderEntity>();

    public DbSet<NoteEntity> Notes => Set<NoteEntity>();

    public DbSet<NoteChecklistItemEntity> NoteChecklistItems => Set<NoteChecklistItemEntity>();

    public DbSet<BudgetCategoryEntity> BudgetCategories => Set<BudgetCategoryEntity>();

    public DbSet<FinanceTransactionEntity> FinanceTransactions => Set<FinanceTransactionEntity>();

    public DbSet<WaterDayGoalEntity> WaterDayGoals => Set<WaterDayGoalEntity>();

    public DbSet<WaterIntakeEntity> WaterIntakes => Set<WaterIntakeEntity>();

    public DbSet<SomniaTaskEntity> Tasks => Set<SomniaTaskEntity>();

    public DbSet<TaskListEntity> TaskLists => Set<TaskListEntity>();

    public DbSet<CalendarEventEntity> CalendarEvents => Set<CalendarEventEntity>();

    public DbSet<SomniaPreferenceEntity> SomniaPreferences => Set<SomniaPreferenceEntity>();

    // Yeni yerli modül tabloları (Odak, Alışkanlıklar, Hızlı Komutlar). // New native module tables (Focus, Habits, QuickLinks).
    public DbSet<FocusSessionEntity> FocusSessions => Set<FocusSessionEntity>();

    public DbSet<HabitEntity> Habits => Set<HabitEntity>();

    public DbSet<HabitLogEntity> HabitLogs => Set<HabitLogEntity>();

    public DbSet<QuickLinkEntity> QuickLinks => Set<QuickLinkEntity>();

    // Namaz takibi, ek ibadet ve kaza defteri tabloları. // Prayer tracking, extra prayers, and Qaza ledger tables.
    public DbSet<PrayerLogEntity> PrayerLogs => Set<PrayerLogEntity>();

    public DbSet<PrayerExtraLogEntity> PrayerExtraLogs => Set<PrayerExtraLogEntity>();

    public DbSet<PrayerQazaEntity> PrayerQazaBalances => Set<PrayerQazaEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OrbitModuleEntity>(entity =>
        {
            entity.HasKey(module => module.Id);
            entity.Property(module => module.Id).HasMaxLength(64);
            entity.Property(module => module.Name).IsRequired();
            entity.Property(module => module.Description).IsRequired();
            entity.Property(module => module.Icon).IsRequired();
            entity.HasIndex(module => module.OrbitSlot).IsUnique();
        });

        modelBuilder.Entity<NoteFolderEntity>(entity =>
        {
            entity.HasKey(folder => folder.Id);
            entity.Property(folder => folder.Name).IsRequired();
            entity.Property(folder => folder.GoogleDriveFolderId).HasMaxLength(256);
        });

        modelBuilder.Entity<NoteEntity>(entity =>
        {
            entity.HasKey(note => note.Id);
            entity.Property(note => note.Title).IsRequired();
            entity.Property(note => note.Content).IsRequired();
            entity.Property(note => note.Tag).IsRequired();
            entity.Property(note => note.Color).IsRequired();
            entity.Property(note => note.GoogleDriveFileId).HasMaxLength(256);
            entity.Property(note => note.IsDeleted).HasDefaultValue(false);
            entity.HasIndex(note => note.GoogleDriveFileId);
            entity.HasOne(note => note.Folder)
                .WithMany(folder => folder.Notes)
                .HasForeignKey(note => note.FolderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<NoteChecklistItemEntity>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Text).IsRequired();
            entity.HasOne(item => item.Note)
                .WithMany(note => note.ChecklistItems)
                .HasForeignKey(item => item.NoteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BudgetCategoryEntity>(entity =>
        {
            entity.HasKey(category => category.Id);
            entity.Property(category => category.Name).IsRequired();
            entity.Property(category => category.BudgetLimit).HasPrecision(18, 2);
            entity.HasIndex(category => category.Name).IsUnique();
        });

        modelBuilder.Entity<FinanceTransactionEntity>(entity =>
        {
            entity.HasKey(transaction => transaction.Id);
            entity.Property(transaction => transaction.Amount).HasPrecision(18, 2);
            entity.Property(transaction => transaction.Title).IsRequired();
            entity.HasOne(transaction => transaction.BudgetCategory)
                .WithMany(category => category.Transactions)
                .HasForeignKey(transaction => transaction.BudgetCategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WaterDayGoalEntity>(entity =>
        {
            entity.HasKey(goal => goal.LocalDate);
        });

        modelBuilder.Entity<WaterIntakeEntity>(entity =>
        {
            entity.HasKey(intake => intake.Id);
            entity.Property(intake => intake.Label).IsRequired();
            entity.HasIndex(intake => intake.RecordedAt);
        });

        modelBuilder.Entity<SomniaTaskEntity>(entity =>
        {
            entity.HasKey(task => task.Id);
            entity.Property(task => task.Title).IsRequired();
            entity.Property(task => task.Notes).IsRequired().HasDefaultValue(string.Empty);
            entity.Property(task => task.Category).IsRequired();
            entity.Property(task => task.GoogleTaskId).HasMaxLength(256);
            entity.Property(task => task.GoogleTaskListId).HasMaxLength(256);
            entity.Property(task => task.IsDeleted).HasDefaultValue(false);
            entity.HasIndex(task => task.DueAt);
            entity.HasIndex(task => task.GoogleTaskId);
        });

        modelBuilder.Entity<TaskListEntity>(entity =>
        {
            entity.HasKey(list => list.Id);
            entity.Property(list => list.Name).IsRequired().HasMaxLength(120);
            entity.HasIndex(list => list.Name).IsUnique();
        });

        modelBuilder.Entity<CalendarEventEntity>(entity =>
        {
            entity.HasKey(calendarEvent => calendarEvent.Id);
            entity.Property(calendarEvent => calendarEvent.Title).IsRequired();
            entity.Property(calendarEvent => calendarEvent.Description).IsRequired().HasDefaultValue(string.Empty);
            entity.Property(calendarEvent => calendarEvent.EventType).IsRequired();
            entity.Property(calendarEvent => calendarEvent.Location).IsRequired();
            entity.Property(calendarEvent => calendarEvent.Frequency).HasDefaultValue(RecurrenceFrequency.None);
            entity.Property(calendarEvent => calendarEvent.Interval).HasDefaultValue(1);
            entity.Property(calendarEvent => calendarEvent.WeekdaysMask).HasDefaultValue(0);
            entity.Property(calendarEvent => calendarEvent.GoogleEventId).HasMaxLength(256);
            entity.Property(calendarEvent => calendarEvent.UpdatedAt).HasDefaultValue(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            entity.Property(calendarEvent => calendarEvent.IsDeleted).HasDefaultValue(false);
            entity.HasIndex(calendarEvent => calendarEvent.StartAt);
            entity.HasIndex(calendarEvent => calendarEvent.GoogleEventId);
        });

        modelBuilder.Entity<SomniaPreferenceEntity>(entity =>
        {
            entity.HasKey(preference => preference.Key);
            entity.Property(preference => preference.Key).HasMaxLength(128);
            entity.Property(preference => preference.Value).IsRequired();
        });

        modelBuilder.Entity<FocusSessionEntity>(entity =>
        {
            entity.HasKey(session => session.Id);
            entity.Property(session => session.Title).IsRequired().HasMaxLength(200);
            entity.Property(session => session.SessionType).IsRequired().HasMaxLength(32);
            entity.HasIndex(session => session.CompletedAt);
        });

        modelBuilder.Entity<HabitEntity>(entity =>
        {
            entity.HasKey(habit => habit.Id);
            entity.Property(habit => habit.Name).IsRequired().HasMaxLength(160);
            entity.Property(habit => habit.Description).IsRequired().HasDefaultValue(string.Empty);
            entity.Property(habit => habit.Category).IsRequired().HasMaxLength(64);
        });

        modelBuilder.Entity<HabitLogEntity>(entity =>
        {
            entity.HasKey(log => log.Id);
            entity.HasIndex(log => new { log.HabitId, log.CompletedDate }).IsUnique();
            entity.HasOne(log => log.Habit)
                .WithMany(habit => habit.Logs)
                .HasForeignKey(log => log.HabitId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuickLinkEntity>(entity =>
        {
            entity.HasKey(link => link.Id);
            entity.Property(link => link.Title).IsRequired().HasMaxLength(160);
            entity.Property(link => link.Target).IsRequired().HasMaxLength(1024);
            entity.Property(link => link.Category).IsRequired().HasMaxLength(64);
            entity.Property(link => link.Icon).IsRequired().HasMaxLength(64);
        });

        modelBuilder.Entity<PrayerLogEntity>(entity =>
        {
            entity.HasKey(log => log.Id);
            entity.HasIndex(log => new { log.Date, log.PrayerSlot }).IsUnique();
            entity.HasIndex(log => log.Date);
        });

        modelBuilder.Entity<PrayerExtraLogEntity>(entity =>
        {
            entity.HasKey(log => log.Id);
            entity.HasIndex(log => new { log.Date, log.ExtraKind }).IsUnique();
            entity.HasIndex(log => log.Date);
        });

        modelBuilder.Entity<PrayerQazaEntity>(entity =>
        {
            entity.HasKey(qaza => qaza.PrayerSlot);
            entity.Property(qaza => qaza.PrayerSlot).ValueGeneratedNever();
        });
    }
}
