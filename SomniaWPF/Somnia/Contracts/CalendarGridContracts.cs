// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

namespace SomniaWPF.Somnia.Contracts;

// Outlook tarzı Takvim görünüm modları (Gün, Çalışma Haftası, Hafta, Ay).
// Outlook-style Calendar display modes (Day, Work Week, Week, Month).
public enum CalendarDisplayMode
{
    Day = 0,
    WorkWeek = 1,
    Week = 2,
    Month = 3
}

// Sol mini takvimdeki tek bir gün hücresi.
// Single day cell rendered inside the Outlook-style left mini calendar.
public sealed record MiniCalendarDayCell(
    DateOnly Date,
    string DayNumberText,
    bool IsCurrentMonth,
    bool IsToday,
    bool IsSelected,
    bool HasIndicator);

// Sol mini takvim yıl/ay seçicisindeki 12 aydan biri (Oca..Ara).
// Single month tile (Jan..Dec) inside the mini calendar year/month picker.
public sealed record MiniCalendarMonthOption(
    int Year,
    int Month,
    string ShortLabel,
    bool IsCurrentDisplayMonth,
    bool IsActualCurrentMonth);

// Aylık ızgara tarih sınırları (Pazartesi başlangıçlı 35 veya 42 günlük aralık).
// Month grid date bounds spanning 35 or 42 Monday-aligned calendar cells.
public sealed record CalendarMonthGridBounds(
    int Year,
    int Month,
    DateOnly GridStart,
    DateOnly GridEnd,
    int TotalWeeks);
