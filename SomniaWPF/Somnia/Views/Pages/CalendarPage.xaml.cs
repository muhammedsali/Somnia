// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Services;
using SomniaWPF.Somnia.ViewModels;

namespace SomniaWPF.Somnia.Views.Pages;

// Outlook tarzı Takvim sayfası arka plan kodu; gün seçimi ve kayar etkinlik düzenleyici formunu yönetir.
// Code-behind for Outlook-style Calendar page managing date clicks and slide-over event editor form.
public partial class CalendarPage : Page
{
    public CalendarPage()
    {
        InitializeComponent();
        CultureInfo tr = SomniaFormatters.TurkishCulture;
        MondayCheckBox.Content = tr.DateTimeFormat.GetAbbreviatedDayName(DayOfWeek.Monday);
        TuesdayCheckBox.Content = tr.DateTimeFormat.GetAbbreviatedDayName(DayOfWeek.Tuesday);
        WednesdayCheckBox.Content = tr.DateTimeFormat.GetAbbreviatedDayName(DayOfWeek.Wednesday);
        ThursdayCheckBox.Content = tr.DateTimeFormat.GetAbbreviatedDayName(DayOfWeek.Thursday);
        FridayCheckBox.Content = tr.DateTimeFormat.GetAbbreviatedDayName(DayOfWeek.Friday);
        SaturdayCheckBox.Content = tr.DateTimeFormat.GetAbbreviatedDayName(DayOfWeek.Saturday);
        SundayCheckBox.Content = tr.DateTimeFormat.GetAbbreviatedDayName(DayOfWeek.Sunday);
        StartDatePicker.SelectedDate = DateTime.Today;
    }

    private CalendarViewModel ViewModel => (CalendarViewModel)DataContext;

    private async void MonthCell_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: DateOnly date })
        {
            return;
        }

        try
        {
            await ViewModel.SelectDateCommand.ExecuteAsync(date);
            if (e.ClickCount >= 2)
            {
                OpenEditorForDate(date);
            }
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private void NewEvent_Click(object sender, RoutedEventArgs e) =>
        OpenEditorForDate(ViewModel.SelectedDate);

    private void NewEventForSelectedDay_Click(object sender, RoutedEventArgs e) =>
        OpenEditorForDate(ViewModel.SelectedDate);

    private void AddEventOnDate_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: DateOnly date })
        {
            OpenEditorForDate(date);
        }
    }

    private void OpenEditorForDate(DateOnly date)
    {
        ViewModel.BeginCreate(openEditor: true);
        ClearEditor(date);
        TitleTextBox.Focus();
    }

    private void EditEvent_Click(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (sender is not FrameworkElement { Tag: CalendarOccurrence occurrence })
        {
            return;
        }

        ViewModel.BeginEdit(occurrence);
        TitleTextBox.Text = occurrence.Title;
        DescriptionTextBox.Text = occurrence.Description;
        LocationTextBox.Text = occurrence.Location;
        StartDatePicker.SelectedDate = occurrence.SeriesStartAt.Date;
        StartTimeTextBox.Text = TimeOnly.FromDateTime(occurrence.SeriesStartAt).ToString("HH:mm", SomniaFormatters.TurkishCulture);
        DurationTextBox.Text = ((int)(occurrence.EndAt - occurrence.StartAt).TotalMinutes).ToString(SomniaFormatters.TurkishCulture);
        EventTypeComboBox.SelectedValue = occurrence.EventType;
        FrequencyComboBox.SelectedValue = occurrence.Frequency;
        IntervalTextBox.Text = occurrence.Interval.ToString(SomniaFormatters.TurkishCulture);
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
                    SomniaFormatters.TurkishCulture,
                    DateTimeStyles.None,
                    out TimeOnly startTime))
            {
                throw new FormatException("Geçerli bir başlangıç tarihi ve saati girin (ör. 10:00).");
            }

            if (!double.TryParse(
                    DurationTextBox.Text,
                    NumberStyles.Number,
                    SomniaFormatters.TurkishCulture,
                    out double durationMinutes) ||
                durationMinutes <= 0)
            {
                throw new FormatException("Süre için pozitif bir dakika değeri girin (ör. 60).");
            }

            int interval = 1;
            if (!string.IsNullOrWhiteSpace(IntervalTextBox.Text) &&
                !int.TryParse(IntervalTextBox.Text, NumberStyles.Integer, SomniaFormatters.TurkishCulture, out interval))
            {
                throw new FormatException("Geçerli bir tekrar aralığı girin.");
            }

            if (EventTypeComboBox.SelectedItem is not ComboBoxItem { Tag: string eventType } ||
                FrequencyComboBox.SelectedItem is not ComboBoxItem { Tag: RecurrenceFrequency frequency })
            {
                throw new InvalidOperationException("Etkinlik türü ve tekrar sıklığı seçin.");
            }

            CalendarEventDraft draft = new()
            {
                Title = TitleTextBox.Text,
                Description = DescriptionTextBox.Text,
                StartDate = DateOnly.FromDateTime(startDate),
                StartTime = startTime,
                Duration = TimeSpan.FromMinutes(durationMinutes),
                EventType = eventType,
                Location = string.IsNullOrWhiteSpace(LocationTextBox.Text) ? "Belirtilmedi" : LocationTextBox.Text,
                Frequency = frequency,
                Interval = interval,
                SelectedWeekdays = GetSelectedWeekdays(),
                EndDate = EndDatePicker.SelectedDate is DateTime endDate
                    ? DateOnly.FromDateTime(endDate)
                    : null
            };
            await ViewModel.SaveAsync(draft);
            ViewModel.BeginCreate();
            ClearEditor(ViewModel.SelectedDate);
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private async void DeleteEvent_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.DeleteEditingAsync();
            ClearEditor(ViewModel.SelectedDate);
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

    private void ClearEditor(DateOnly? date = null)
    {
        TitleTextBox.Clear();
        DescriptionTextBox.Clear();
        LocationTextBox.Clear();
        StartDatePicker.SelectedDate = (date ?? DateOnly.FromDateTime(DateTime.Today)).ToDateTime(TimeOnly.MinValue);
        StartTimeTextBox.Text = "10:00";
        DurationTextBox.Text = "60";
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
        MessageBox.Show(
            Window.GetWindow(this),
            $"{FindResource("SomniaWorkspaceOperationFailed")}{Environment.NewLine}{exception.Message}",
            FindResource("SomniaCalendarTitle").ToString(),
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
