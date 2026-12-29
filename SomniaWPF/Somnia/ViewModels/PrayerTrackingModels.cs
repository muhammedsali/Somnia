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
    Analytics = 1,
    Qaza = 2,
    Schedule = 3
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
