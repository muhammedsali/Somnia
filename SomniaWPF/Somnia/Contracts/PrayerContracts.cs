// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

namespace SomniaWPF.Somnia.Contracts;

// Günlük altı namaz vakti türleri. // Enumeration of the six daily prayer time entries.
public enum PrayerName
{
    Fajr,
    Sunrise,
    Dhuhr,
    Asr,
    Maghrib,
    Isha
}

// Şehir adı, coğrafi koordinat ve saat dilimi bilgisini taşıyan kayıt.
// Geographic coordinates and UTC offset metadata for a supported city.
public sealed record PrayerCityInfo(
    string Key,
    string Name,
    double Latitude,
    double Longitude,
    double UtcOffsetHours,
    string Country = "Türkiye");

// Tek bir namaz vaktinin hesaplanmış zamanı ve aktiflik durumu.
// Calculated timestamp and status metadata for a single prayer time.
public sealed record PrayerTimeEntry(
    PrayerName Name,
    string DisplayName,
    DateTime Time,
    bool IsCurrent,
    bool IsNext,
    bool IsPassed)
{
    public string FormattedTime => Time.ToString("HH:mm");
}

// Tek bir günün 6 namaz vaktini barındıran tablo satırı.
// Full 6-prayer schedule for a single calendar date.
public sealed record PrayerTimesDaySchedule(
    DateOnly Date,
    string CityName,
    IReadOnlyList<PrayerTimeEntry> Entries)
{
    public string FormattedDate => SomniaWPF.Somnia.Services.SomniaFormatters.FormatShortDate(Date);

    public string FajrTime => GetFormatted(PrayerName.Fajr);
    public string SunriseTime => GetFormatted(PrayerName.Sunrise);
    public string DhuhrTime => GetFormatted(PrayerName.Dhuhr);
    public string AsrTime => GetFormatted(PrayerName.Asr);
    public string MaghribTime => GetFormatted(PrayerName.Maghrib);
    public string IshaTime => GetFormatted(PrayerName.Isha);

    private string GetFormatted(PrayerName prayer) =>
        Entries.FirstOrDefault(e => e.Name == prayer)?.FormattedTime ?? "--:--";
}

// Kullanıcının kalıcı ezan vakti tercihleri (şehir, görev çubuğu, bildirim ve dakika temkin ayarları).
// Persisted user preferences for prayer times, taskbar widget display, notifications, and minute offsets.
public sealed record PrayerSettings(
    string CityKey,
    bool ShowInTaskbar,
    bool EnableNotifications,
    int NotifyMinutesBefore,
    int FajrOffsetMinutes = 0,
    int SunriseOffsetMinutes = 0,
    int DhuhrOffsetMinutes = 0,
    int AsrOffsetMinutes = 0,
    int MaghribOffsetMinutes = 0,
    int IshaOffsetMinutes = 0)
{
    public static PrayerSettings Default => new(
        CityKey: "istanbul",
        ShowInTaskbar: true,
        EnableNotifications: true,
        NotifyMinutesBefore: 10);

    public int GetOffsetMinutes(PrayerName prayer) =>
        prayer switch
        {
            PrayerName.Fajr => FajrOffsetMinutes,
            PrayerName.Sunrise => SunriseOffsetMinutes,
            PrayerName.Dhuhr => DhuhrOffsetMinutes,
            PrayerName.Asr => AsrOffsetMinutes,
            PrayerName.Maghrib => MaghribOffsetMinutes,
            PrayerName.Isha => IshaOffsetMinutes,
            _ => 0
        };
}

// Belirli bir andaki tüm ezan vakti özeti, canlı geri sayım ve 7 günlük takvim.
// Complete live snapshot including countdown, current/next prayer, today's entries, and weekly schedule.
public sealed record PrayerTimesSnapshot(
    PrayerCityInfo City,
    DateTime Now,
    PrayerTimeEntry? CurrentPrayer,
    PrayerTimeEntry NextPrayer,
    TimeSpan TimeRemaining,
    double ProgressPercent,
    IReadOnlyList<PrayerTimeEntry> TodayEntries,
    IReadOnlyList<PrayerTimesDaySchedule> WeeklySchedule,
    string HijriDateText,
    PrayerSettings Settings)
{
    // Görev çubuğu ve ana sayfa için okunaklı kısa kalan süre metni (ör. "42 dk kaldı", "1 sa 15 dk").
    // Compact remaining time label for taskbar widget and dashboard cards.
    public string CompactRemainingText
    {
        get
        {
            TimeSpan clamped = TimeRemaining < TimeSpan.Zero ? TimeSpan.Zero : TimeRemaining;
            int totalMinutes = (int)Math.Ceiling(clamped.TotalMinutes);
            if (clamped.TotalSeconds <= 60)
            {
                return $"{Math.Max(0, (int)Math.Ceiling(clamped.TotalSeconds))} sn kaldı";
            }

            if (totalMinutes < 60)
            {
                return $"{totalMinutes} dk kaldı";
            }

            int hours = (int)clamped.TotalHours;
            int mins = clamped.Minutes;
            return mins > 0 ? $"{hours} sa {mins} dk" : $"{hours} sa kaldı";
        }
    }

    // Dijital saat biçiminde canlı geri sayım (SS:DD:SN).
    // Digital HH:MM:SS live countdown string.
    public string DigitalCountdownText
    {
        get
        {
            TimeSpan clamped = TimeRemaining < TimeSpan.Zero ? TimeSpan.Zero : TimeRemaining;
            int totalHours = (int)clamped.TotalHours;
            return $"{totalHours:00}:{clamped.Minutes:00}:{clamped.Seconds:00}";
        }
    }

    // Görev çubuğu üst satırı için kompakt vakit başlığı (ör. "Akşam 17:45").
    // Compact header text for taskbar display (e.g., "Akşam 17:45").
    public string TaskbarHeaderText => $"{NextPrayer.DisplayName} {NextPrayer.FormattedTime}";
}
