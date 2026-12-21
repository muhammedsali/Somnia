using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.ViewModels;

namespace FluentFlyoutWPF.Somnia.Views.Pages;

public partial class CalendarPage : Page
{
    public CalendarPage()
    {
        InitializeComponent();
        MondayCheckBox.Content = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName(DayOfWeek.Monday);
        TuesdayCheckBox.Content = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName(DayOfWeek.Tuesday);
        WednesdayCheckBox.Content = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName(DayOfWeek.Wednesday);
        ThursdayCheckBox.Content = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName(DayOfWeek.Thursday);
        FridayCheckBox.Content = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName(DayOfWeek.Friday);
        SaturdayCheckBox.Content = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName(DayOfWeek.Saturday);
        SundayCheckBox.Content = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName(DayOfWeek.Sunday);
    }

    private CalendarViewModel ViewModel => (CalendarViewModel)DataContext;

    private async void PreviousWeek_Click(object sender, RoutedEventArgs e) =>
        await MoveWeekAsync(-1);

    private async void NextWeek_Click(object sender, RoutedEventArgs e) =>
        await MoveWeekAsync(1);

    private void NewEvent_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.BeginCreate();
        ClearEditor();
        StartDatePicker.SelectedDate = ViewModel.WeekStartDate.ToDateTime(TimeOnly.MinValue);
    }

    private void EditEvent_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: CalendarOccurrence occurrence })
        {
            return;
        }

        ViewModel.BeginEdit(occurrence);
        TitleTextBox.Text = occurrence.Title;
        LocationTextBox.Text = occurrence.Location;
        StartDatePicker.SelectedDate = occurrence.SeriesStartAt.Date;
        StartTimeTextBox.Text = TimeOnly.FromDateTime(occurrence.SeriesStartAt).ToString(CultureInfo.CurrentCulture);
        DurationTextBox.Text = (occurrence.EndAt - occurrence.StartAt).TotalMinutes.ToString(CultureInfo.CurrentCulture);
        EventTypeComboBox.SelectedValue = occurrence.EventType;
        FrequencyComboBox.SelectedValue = occurrence.Frequency;
        IntervalTextBox.Text = occurrence.Interval.ToString(CultureInfo.CurrentCulture);
        EndDatePicker.SelectedDate = occurrence.EndDate?.ToDateTime(TimeOnly.MinValue);
        SetWeekday(MondayCheckBox, occurrence.SelectedWeekdays, DayOfWeek.Monday);
        SetWeekday(TuesdayCheckBox, occurrence.SelectedWeekdays, DayOfWeek.Tuesday);
        SetWeekday(WednesdayCheckBox, occurrence.SelectedWeekdays, DayOfWeek.Wednesday);
        SetWeekday(ThursdayCheckBox, occurrence.SelectedWeekdays, DayOfWeek.Thursday);
        SetWeekday(FridayCheckBox, occurrence.SelectedWeekdays, DayOfWeek.Friday);
        SetWeekday(SaturdayCheckBox, occurrence.SelectedWeekdays, DayOfWeek.Saturday);
        SetWeekday(SundayCheckBox, occurrence.SelectedWeekdays, DayOfWeek.Sunday);
    }

    private async void SaveEvent_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (StartDatePicker.SelectedDate is not DateTime startDate ||
                !TimeOnly.TryParse(
                    StartTimeTextBox.Text,
                    CultureInfo.CurrentCulture,
                    DateTimeStyles.None,
                    out TimeOnly startTime))
            {
                throw new FormatException("Enter a valid event date and start time.");
            }

            if (!double.TryParse(
                    DurationTextBox.Text,
                    NumberStyles.Number,
                    CultureInfo.CurrentCulture,
                    out double durationMinutes) ||
                durationMinutes <= 0)
            {
                throw new FormatException("Enter a positive event duration in minutes.");
            }

            int interval = 1;
            if (!string.IsNullOrWhiteSpace(IntervalTextBox.Text) &&
                !int.TryParse(IntervalTextBox.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out interval))
            {
                throw new FormatException("Enter a valid recurrence interval.");
            }

            if (EventTypeComboBox.SelectedItem is not ComboBoxItem { Tag: string eventType } ||
                FrequencyComboBox.SelectedItem is not ComboBoxItem { Tag: RecurrenceFrequency frequency })
            {
                throw new InvalidOperationException("Select an event type and recurrence frequency.");
            }

            CalendarEventDraft draft = new()
            {
                Title = TitleTextBox.Text,
                StartDate = DateOnly.FromDateTime(startDate),
                StartTime = startTime,
                Duration = TimeSpan.FromMinutes(durationMinutes),
                EventType = eventType,
                Location = LocationTextBox.Text,
                Frequency = frequency,
                Interval = interval,
                SelectedWeekdays = GetSelectedWeekdays(),
                EndDate = EndDatePicker.SelectedDate is DateTime endDate
                    ? DateOnly.FromDateTime(endDate)
                    : null
            };
            await ViewModel.SaveAsync(draft);
            ViewModel.BeginCreate();
            ClearEditor();
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private async Task MoveWeekAsync(int offset)
    {
        try
        {
            await ViewModel.MoveWeekAsync(offset);
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private IReadOnlyList<DayOfWeek> GetSelectedWeekdays()
    {
        List<DayOfWeek> selected = [];
        AddWeekday(selected, MondayCheckBox, DayOfWeek.Monday);
        AddWeekday(selected, TuesdayCheckBox, DayOfWeek.Tuesday);
        AddWeekday(selected, WednesdayCheckBox, DayOfWeek.Wednesday);
        AddWeekday(selected, ThursdayCheckBox, DayOfWeek.Thursday);
        AddWeekday(selected, FridayCheckBox, DayOfWeek.Friday);
        AddWeekday(selected, SaturdayCheckBox, DayOfWeek.Saturday);
        AddWeekday(selected, SundayCheckBox, DayOfWeek.Sunday);
        return selected;
    }

    private static void AddWeekday(List<DayOfWeek> selected, CheckBox checkbox, DayOfWeek day)
    {
        if (checkbox.IsChecked == true)
        {
            selected.Add(day);
        }
    }

    private static void SetWeekday(
        CheckBox checkbox,
        IReadOnlyList<DayOfWeek> selected,
        DayOfWeek day) =>
        checkbox.IsChecked = selected.Contains(day);

    private void ClearEditor()
    {
        TitleTextBox.Clear();
        LocationTextBox.Clear();
        StartDatePicker.SelectedDate = null;
        StartTimeTextBox.Clear();
        DurationTextBox.Clear();
        EventTypeComboBox.SelectedIndex = 0;
        FrequencyComboBox.SelectedIndex = 0;
        IntervalTextBox.Text = "1";
        EndDatePicker.SelectedDate = null;
        MondayCheckBox.IsChecked = false;
        TuesdayCheckBox.IsChecked = false;
        WednesdayCheckBox.IsChecked = false;
        ThursdayCheckBox.IsChecked = false;
        FridayCheckBox.IsChecked = false;
        SaturdayCheckBox.IsChecked = false;
        SundayCheckBox.IsChecked = false;
    }

    private void ShowOperationError(Exception exception)
    {
        string details = exception is ArgumentException or FormatException or InvalidOperationException
            ? FindResource("SomniaWorkspaceInvalidInput").ToString()!
            : exception.Message;
        MessageBox.Show(
            Window.GetWindow(this),
            $"{FindResource("SomniaWorkspaceOperationFailed")}{Environment.NewLine}{details}",
            FindResource("SomniaCalendarTitle").ToString(),
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
