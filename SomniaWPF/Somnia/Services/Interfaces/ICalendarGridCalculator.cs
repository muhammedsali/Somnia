// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Somnia.Contracts;

namespace SomniaWPF.Somnia.Services.Interfaces;

// Pazartesi başlangıçlı aylık takvim ızgarası, mini takvim ve 12 aylık yıl seçici hesaplama sözleşmesi.
// Pure domain contract computing Monday-first month grids, mini calendars, and 12-month year pickers.
public interface ICalendarGridCalculator
{
    DateOnly GetMondayOfWeek(DateOnly date);

    CalendarMonthGridBounds GetMonthGridBounds(int year, int month);

    IReadOnlyList<MiniCalendarDayCell> BuildMiniCalendarDays(
        int displayYear,
        int displayMonth,
        DateOnly today,
        DateOnly selectedDate,
        IReadOnlySet<DateOnly>? indicatorDates = null);

    IReadOnlyList<MiniCalendarMonthOption> BuildMonthPickerOptions(
        int pickerYear,
        int activeDisplayYear,
        int activeDisplayMonth,
        DateOnly today);

    string FormatGridCellDateLabel(DateOnly date, int displayMonth);

    string FormatMonthYearTitle(int year, int month);
}
