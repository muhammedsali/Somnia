using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FluentFlyoutWPF.Somnia.Data;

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

    public DbSet<CalendarEventEntity> CalendarEvents => Set<CalendarEventEntity>();

    public DbSet<SomniaPreferenceEntity> SomniaPreferences => Set<SomniaPreferenceEntity>();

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
        });

        modelBuilder.Entity<NoteEntity>(entity =>
        {
            entity.HasKey(note => note.Id);
            entity.Property(note => note.Title).IsRequired();
            entity.Property(note => note.Content).IsRequired();
            entity.Property(note => note.Tag).IsRequired();
            entity.Property(note => note.Color).IsRequired();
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
            entity.Property(task => task.Category).IsRequired();
            entity.HasIndex(task => task.DueAt);
        });

        modelBuilder.Entity<CalendarEventEntity>(entity =>
        {
            entity.HasKey(calendarEvent => calendarEvent.Id);
            entity.Property(calendarEvent => calendarEvent.Title).IsRequired();
            entity.Property(calendarEvent => calendarEvent.EventType).IsRequired();
            entity.Property(calendarEvent => calendarEvent.Location).IsRequired();
            entity.Property(calendarEvent => calendarEvent.Frequency).HasDefaultValue(RecurrenceFrequency.None);
            entity.Property(calendarEvent => calendarEvent.Interval).HasDefaultValue(1);
            entity.Property(calendarEvent => calendarEvent.WeekdaysMask).HasDefaultValue(0);
            entity.HasIndex(calendarEvent => calendarEvent.StartAt);
        });

        modelBuilder.Entity<SomniaPreferenceEntity>(entity =>
        {
            entity.HasKey(preference => preference.Key);
            entity.Property(preference => preference.Key).HasMaxLength(128);
            entity.Property(preference => preference.Value).IsRequired();
        });
    }
}
