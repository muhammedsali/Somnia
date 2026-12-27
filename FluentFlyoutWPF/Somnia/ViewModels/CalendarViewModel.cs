using CommunityToolkit.Mvvm.ComponentModel;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Services;

namespace FluentFlyoutWPF.Somnia.ViewModels;

// Takvim sayfası ViewModel'i: Türkçe hafta aralığı, oluşturma, düzenleme ve silme.
// Calendar page ViewModel with Turkish week range label, create, edit, and delete support.
public partial class CalendarViewModel(CalendarService calendarService) : ObservableObject
{
    [ObservableProperty]
    private IReadOnlyList<CalendarOccurrence> occurrences = [];

    [ObservableProperty]
    private DateOnly weekStartDate = GetWeekStart(DateOnly.FromDateTime(DateTime.Today));

    [ObservableProperty]
    private string weekRangeDisplay = string.Empty;

    [ObservableProperty]
    private bool isEditing;

    public Guid? EditingEventId { get; private set; }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        DateOnly weekEnd = WeekStartDate.AddDays(6);
        WeekRangeDisplay = SomniaFormatters.FormatDateRange(WeekStartDate, weekEnd);
        Occurrences = await calendarService.GetOccurrencesAsync(
            WeekStartDate,
            weekEnd,
            cancellationToken);
    }

    public async Task MoveWeekAsync(int offset, CancellationToken cancellationToken = default)
    {
        WeekStartDate = WeekStartDate.AddDays(offset * 7);
        await LoadAsync(cancellationToken);
    }

    public async Task GoToTodayAsync(CancellationToken cancellationToken = default)
    {
        WeekStartDate = GetWeekStart(DateOnly.FromDateTime(DateTime.Today));
        await LoadAsync(cancellationToken);
    }

    public void BeginEdit(CalendarOccurrence occurrence)
    {
        ArgumentNullException.ThrowIfNull(occurrence);
        EditingEventId = occurrence.EventId;
        IsEditing = true;
    }

    public void BeginCreate()
    {
        EditingEventId = null;
        IsEditing = false;
    }

    public async Task<Guid?> SaveAsync(
        CalendarEventDraft draft,
        CancellationToken cancellationToken = default)
    {
        if (EditingEventId is Guid eventId)
        {
            await calendarService.UpdateAsync(eventId, draft, cancellationToken);
            await LoadAsync(cancellationToken);
            return eventId;
        }

        Guid createdId = await calendarService.CreateAsync(draft, cancellationToken);
        await LoadAsync(cancellationToken);
        return createdId;
    }

    public async Task DeleteEditingAsync(CancellationToken cancellationToken = default)
    {
        if (EditingEventId is not Guid eventId)
        {
            return;
        }

        await calendarService.DeleteAsync(eventId, cancellationToken);
        BeginCreate();
        await LoadAsync(cancellationToken);
    }

    private static DateOnly GetWeekStart(DateOnly date) =>
        date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
}
