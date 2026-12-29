// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Somnia.Contracts;
using Wpf.Ui.Controls;

namespace SomniaWPF.Somnia.ViewModels;

// Ezan Vakitleri ve Namaz Takibi sayfasının üst sekme görünüm modları.
// Top-level segmented tab modes for the Prayer Times & Tracking page.
public enum PrayerPageTab
{
    Tracking = 0,
    MonthlyCalendar = 1,
    Analytics = 2,
    Qaza = 3,
    Schedule = 4
}

// Günlük 5 vakit namaz takibi satır/kart görünüm modeli.
// Interactive display model for one of the five daily fard prayer tracking cards.
public sealed record PrayerSlotTrackingCard(
    DailyPrayerSlot Slot,
    string DisplayName,
    bool IsFridayDhuhr,
    string RekatInfo,
    string TimeWindowText,
    SymbolRegular IconSymbol,
    PrayerCompletionStatus Status,
    bool SunnahCompleted,
    bool IsCurrentTimeWindow,
    bool IsNextTimeWindow,
    string TimeStatusBadge)
{
    public bool IsCompleted => PrayerTrackingMetadata.IsCompletedStatus(Status);

    public bool IsNotPrayed => Status == PrayerCompletionStatus.NotPrayed;

    public bool IsOnTime => Status == PrayerCompletionStatus.OnTime;

    public bool IsCongregation => Status == PrayerCompletionStatus.Congregation;

    public bool IsQaza => Status == PrayerCompletionStatus.Qaza;

    public bool IsExcused => Status == PrayerCompletionStatus.Excused;

    public string StatusLabel => Status == PrayerCompletionStatus.NotPrayed
        ? "Bekliyor"
        : PrayerTrackingMetadata.GetStatusLabel(Status);

    public string PrimaryToggleTooltip => IsCompleted
        ? $"{DisplayName} işaretini kaldırmak için tıklayın"
        : $"{DisplayName} namazını kılındı olarak işaretlemek için tıklayın";

    // Durum chip komut parametreleri (XAML DataTemplate'lerinde doğrudan bağlanır).
    // Command parameter payloads for inline status selector chips.
    public string OnTimeCommandParam => $"{Slot}:OnTime";

    public string CongregationCommandParam => $"{Slot}:Congregation";

    public string QazaCommandParam => $"{Slot}:Qaza";

    public string ExcusedCommandParam => $"{Slot}:Excused";
}

// Ana Sayfa (Orbit) üzerindeki tek tık 5 vakit hızlı işaretleme çipi modeli.
// Compact one-tap daily prayer chip displayed on the Home (Orbit) dashboard.
public sealed record OrbitQuickPrayerChip(
    DailyPrayerSlot Slot,
    string DisplayName,
    string TimeText,
    PrayerCompletionStatus Status,
    bool IsCurrent,
    bool IsNext)
{
    public bool IsCompleted => PrayerTrackingMetadata.IsCompletedStatus(Status);

    public bool IsCongregation => Status == PrayerCompletionStatus.Congregation;

    public bool IsQaza => Status == PrayerCompletionStatus.Qaza;

    public bool IsExcused => Status == PrayerCompletionStatus.Excused;

    public string StatusShortText => IsCompleted
        ? PrayerTrackingMetadata.GetStatusLabel(Status)
        : TimeText;

    public string TooltipText => IsCompleted
        ? $"{DisplayName} ({TimeText}) • {PrayerTrackingMetadata.GetStatusLabel(Status)} — değiştirmek için tıklayın"
        : $"{DisplayName} ({TimeText}) • Kılındı işaretlemek için tıklayın";
}

// Kaza Namazı Defteri vakit kartı görünüm modeli.
// Display model for a single prayer category card inside the Qaza ledger tab.
public sealed record PrayerQazaCardItem(
    QazaPrayerSlot Slot,
    string DisplayName,
    int RemainingCount,
    int CompletedCount)
{
    public bool HasRemaining => RemainingCount > 0;
}

// Outlook aylık namaz takvimindeki tek bir vakit mini göstergesi (S / Ö / İ / A / Y).
// Mini prayer slot pill inside an Outlook monthly prayer calendar day cell.
public sealed record PrayerMonthCellDot(
    DailyPrayerSlot Slot,
    string Initial,
    PrayerCompletionStatus Status,
    string Tooltip)
{
    public bool IsCompleted => PrayerTrackingMetadata.IsCompletedStatus(Status);
}

// Outlook aylık namaz takvimi gün hücresi modeli.
// Single day cell inside the Outlook-style monthly prayer calendar grid.
public sealed record PrayerMonthGridDayCell(
    DateOnly Date,
    string DateLabel,
    bool IsCurrentMonth,
    bool IsToday,
    bool IsSelected,
    bool IsFuture,
    int CompletedCount,
    IReadOnlyList<PrayerMonthCellDot> Dots)
{
    public bool IsPerfectDay => CompletedCount >= 5;

    public string CountLabel => IsFuture ? string.Empty : $"{CompletedCount}/5";
}
