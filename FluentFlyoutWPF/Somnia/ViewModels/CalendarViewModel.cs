using CommunityToolkit.Mvvm.ComponentModel;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Services;

namespace FluentFlyoutWPF.Somnia.ViewModels;

public partial class CalendarViewModel(CalendarService calendarService) : ObservableObject
{
    [ObservableProperty]
    private IReadOnlyList<CalendarOccurrence> occurrences = [];

    [ObservableProperty]
    private DateOnly weekStartDate = GetWeekStart(DateOnly.FromDateTime(DateTime.Today));

    public Guid? EditingEventId { get; private set; }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        Occurrences = await calendarService.GetOccurrencesAsync(
            WeekStartDate,
            WeekStartDate.AddDays(6),
            cancellationToken);
    }

    public async Task MoveWeekAsync(int offset, CancellationToken cancellationToken = default)
    {
        WeekStartDate = WeekStartDate.AddDays(offset * 7);
        await LoadAsync(cancellationToken);
    }

    public void BeginEdit(CalendarOccurrence occurrence)
    {
        ArgumentNullException.ThrowIfNull(occurrence);
        EditingEventId = occurrence.EventId;
    }

    public void BeginCreate() => EditingEventId = null;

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

    private static DateOnly GetWeekStart(DateOnly date) =>
        date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
}
