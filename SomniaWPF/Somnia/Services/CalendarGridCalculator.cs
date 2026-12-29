// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Services.Interfaces;

namespace SomniaWPF.Somnia.Services;

// Outlook tarzı Pazartesi başlangıçlı aylık ızgara ve sol mini takvim hesaplayıcısı (saf SOLID domain servisi).
// Pure SOLID calculator for Monday-first Outlook month grids, mini calendar cells, and 12-month pickers.
public sealed class CalendarGridCalculator : ICalendarGridCalculator
{
    private static readonly string[] TurkishMonthAbbreviations =
    [
        "Oca", "Şub", "Mar", "Nis",
        "May", "Haz", "Tem", "Ağu",
        "Eyl", "Eki", "Kas", "Ara"
    ];

    private static readonly string[] TurkishMonthNames =
    [
        "Ocak", "Şubat", "Mart", "Nisan",
        "Mayıs", "Haziran", "Temmuz", "Ağustos",
        "Eylül", "Ekim", "Kasım", "Aralık"
    ];

    public DateOnly GetMondayOfWeek(DateOnly date) =>
        date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    public CalendarMonthGridBounds GetMonthGridBounds(int year, int month)
    {
        DateOnly firstOfMonth = new(year, month, 1);
        DateOnly lastOfMonth = new(year, month, DateTime.DaysInMonth(year, month));
        DateOnly gridStart = GetMondayOfWeek(firstOfMonth);
        DateOnly lastWeekMonday = GetMondayOfWeek(lastOfMonth);
        DateOnly gridEnd = lastWeekMonday.AddDays(6);

        int totalDays = gridEnd.DayNumber - gridStart.DayNumber + 1;
        int totalWeeks = Math.Max(5, totalDays / 7);
        gridEnd = gridStart.AddDays((totalWeeks * 7) - 1);

        return new CalendarMonthGridBounds(year, month, gridStart, gridEnd, totalWeeks);
    }

    public IReadOnlyList<MiniCalendarDayCell> BuildMiniCalendarDays(
        int displayYear,
        int displayMonth,
        DateOnly today,
        DateOnly selectedDate,
        IReadOnlySet<DateOnly>? indicatorDates = null)
    {
        DateOnly firstOfMonth = new(displayYear, displayMonth, 1);
        DateOnly gridStart = GetMondayOfWeek(firstOfMonth);

        // Mini takvim her zaman sabit 6 satır x 7 sütun (42 hücre) gösterir; boyut sıçraması olmaz.
        // Mini calendar always renders a fixed 6x7 (42-cell) matrix to prevent layout jumps.
        MiniCalendarDayCell[] cells = new MiniCalendarDayCell[42];
        for (int i = 0; i < 42; i++)
        {
            DateOnly day = gridStart.AddDays(i);
            cells[i] = new MiniCalendarDayCell(
                day,
                day.Day.ToString(CultureInfo.InvariantCulture),
                IsCurrentMonth: day.Year == displayYear && day.Month == displayMonth,
                IsToday: day == today,
                IsSelected: day == selectedDate,
                HasIndicator: indicatorDates is not null && indicatorDates.Contains(day));
        }

        return cells;
    }

    public IReadOnlyList<MiniCalendarMonthOption> BuildMonthPickerOptions(
        int pickerYear,
        int activeDisplayYear,
        int activeDisplayMonth,
        DateOnly today)
    {
        MiniCalendarMonthOption[] options = new MiniCalendarMonthOption[12];
        for (int month = 1; month <= 12; month++)
        {
            options[month - 1] = new MiniCalendarMonthOption(
                pickerYear,
                month,
                TurkishMonthAbbreviations[month - 1],
                IsCurrentDisplayMonth: pickerYear == activeDisplayYear && month == activeDisplayMonth,
                IsActualCurrentMonth: pickerYear == today.Year && month == today.Month);
        }

        return options;
    }

    // Outlook aylık hücre başlık kuralı: ayın ilk günü ve ay dışındaki ilk hücrede "Ara 1", "Kas 30", "Oca 1" gibi kısaltma göster.
    // Outlook cell date label rule: include short month prefix on day 1 and leading/trailing month transition cells.
    public string FormatGridCellDateLabel(DateOnly date, int displayMonth)
    {
        if (date.Day == 1 || (date.Month != displayMonth && date.Day == DateTime.DaysInMonth(date.Year, date.Month)))
        {
            return $"{TurkishMonthAbbreviations[date.Month - 1]} {date.Day}";
        }

        return date.Day.ToString(CultureInfo.InvariantCulture);
    }

    public string FormatMonthYearTitle(int year, int month) =>
        $"{TurkishMonthNames[Math.Clamp(month, 1, 12) - 1]} {year}";
}
