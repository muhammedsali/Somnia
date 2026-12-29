// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Somnia.Contracts;

namespace SomniaWPF.Somnia.ViewModels;

// Outlook aylık takvim ızgarasındaki tek bir gün kutusu modeli.
// Display model for a single day cell inside the Outlook-style monthly calendar grid.
public sealed record CalendarMonthCellItem(
    DateOnly Date,
    string DateLabel,
    bool IsCurrentMonth,
    bool IsToday,
    bool IsSelected,
    IReadOnlyList<CalendarOccurrence> VisibleEvents,
    int OverflowEventCount)
{
    public bool HasOverflow => OverflowEventCount > 0;

    public string OverflowLabel => $"+{OverflowEventCount} daha";
}

// Gün, Çalışma Haftası ve Hafta görünümlerindeki dikey gün sütunu modeli.
// Column presentation model for Day, Work Week, and Week calendar views.
public sealed record CalendarDayColumnItem(
    DateOnly Date,
    string ShortDayName,
    string DayNumberText,
    string FullDateLabel,
    bool IsToday,
    bool IsSelected,
    IReadOnlyList<CalendarOccurrence> Events)
{
    public bool IsEmpty => Events.Count == 0;
}
