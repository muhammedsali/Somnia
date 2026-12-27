// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Classes.Settings;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Services.Interfaces;

namespace SomniaWPF.Somnia.Services;

// Ezan vakti ayarlarını yönetir, canlı geri sayımı hesaplar ve görev çubuğu + UI katmanlarını senkronize eder.
// Manages prayer time settings, computes live countdown snapshots, and synchronizes taskbar and UI layers.
public sealed class PrayerTimesService : IPrayerTimesService
{
    private readonly IPrayerTimesCalculator calculator;
    private readonly Func<PrayerSettings> readSettings;
    private readonly Action<PrayerSettings> writeSettings;

    // Görev çubuğu ve Somnia sayfalarının paylaştığı canlı örnek (ayar değişikliklerini anlık paylaşır).
    // Shared instance enabling instant synchronization between the taskbar widget and Somnia pages.
    public static PrayerTimesService Shared { get; } = new(
        new DiyanetPrayerTimesCalculator(),
        ReadFromUserSettings,
        WriteToUserSettings);

    public PrayerTimesService(
        IPrayerTimesCalculator calculator,
        Func<PrayerSettings> readSettings,
        Action<PrayerSettings> writeSettings)
    {
        this.calculator = calculator ?? throw new ArgumentNullException(nameof(calculator));
        this.readSettings = readSettings ?? throw new ArgumentNullException(nameof(readSettings));
        this.writeSettings = writeSettings ?? throw new ArgumentNullException(nameof(writeSettings));
    }

    public event Action? SettingsChanged;

    public IReadOnlyList<PrayerCityInfo> GetCities() => PrayerCityCatalog.Cities;

    public PrayerCityInfo ResolveCity(string? cityKey) => PrayerCityCatalog.Resolve(cityKey);

    public PrayerSettings GetSettings() => readSettings();

    public Task SaveSettingsAsync(PrayerSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        cancellationToken.ThrowIfCancellationRequested();
        writeSettings(settings);
        SettingsChanged?.Invoke();
        return Task.CompletedTask;
    }

    // Dışarıdan (ör. Görev Çubuğu Ayarları sayfasından) ayar değiştiğinde dinleyicileri tetikler.
    // Allows external settings pages to broadcast prayer settings updates immediately.
    public void NotifySettingsChanged() => SettingsChanged?.Invoke();

    public PrayerTimesSnapshot GetSnapshot(DateTime? nowOverride = null)
    {
        DateTime now = nowOverride ?? DateTime.Now;
        DateOnly today = DateOnly.FromDateTime(now);
        PrayerSettings settings = GetSettings();
        PrayerCityInfo city = ResolveCity(settings.CityKey);

        PrayerTimesDaySchedule todaySchedule = calculator.CalculateDay(city, today, settings);
        PrayerTimesDaySchedule yesterdaySchedule = calculator.CalculateDay(city, today.AddDays(-1), settings);
        PrayerTimesDaySchedule tomorrowSchedule = calculator.CalculateDay(city, today.AddDays(1), settings);

        PrayerTimeEntry? next = todaySchedule.Entries.FirstOrDefault(entry => entry.Time > now);
        PrayerTimeEntry? current;
        DateTime previousBoundary;
        PrayerTimeEntry resolvedNext;

        if (next is not null)
        {
            resolvedNext = next;
            int nextIndex = todaySchedule.Entries.ToList().FindIndex(e => e.Name == next.Name);
            if (nextIndex > 0)
            {
                current = todaySchedule.Entries[nextIndex - 1];
                previousBoundary = current.Time;
            }
            else
            {
                // Gece yarısı ile İmsak arası: önceki vakit dünün Yatsı vaktidir.
                // Between midnight and Fajr: current prayer is yesterday's Isha.
                current = yesterdaySchedule.Entries.Last();
                previousBoundary = current.Time;
            }
        }
        else
        {
            // Yatsı geçtikten sonra: şu an Yatsı vakti, sıradaki vakit yarının İmsak vaktidir.
            // After today's Isha: current is Isha, next is tomorrow's Fajr.
            current = todaySchedule.Entries.Last();
            previousBoundary = current.Time;
            resolvedNext = tomorrowSchedule.Entries.First();
        }

        TimeSpan remaining = resolvedNext.Time - now;
        if (remaining < TimeSpan.Zero)
        {
            remaining = TimeSpan.Zero;
        }

        double totalWindowSeconds = (resolvedNext.Time - previousBoundary).TotalSeconds;
        double elapsedSeconds = (now - previousBoundary).TotalSeconds;
        double progressPercent = totalWindowSeconds > 0
            ? Math.Clamp(Math.Round((elapsedSeconds / totalWindowSeconds) * 100.0, 1), 0.0, 100.0)
            : 0.0;

        PrayerTimeEntry[] markedToday = todaySchedule.Entries
            .Select(entry =>
            {
                bool isNext = resolvedNext.Time.Date == today.ToDateTime(TimeOnly.MinValue).Date &&
                              entry.Name == resolvedNext.Name;
                bool isCurrent = current is not null &&
                                 current.Time.Date == today.ToDateTime(TimeOnly.MinValue).Date &&
                                 entry.Name == current.Name;
                bool isPassed = entry.Time <= now && !isCurrent;
                return entry with
                {
                    IsCurrent = isCurrent,
                    IsNext = isNext,
                    IsPassed = isPassed
                };
            })
            .ToArray();

        PrayerTimeEntry resolvedNextMarked = resolvedNext with { IsNext = true };
        PrayerTimeEntry? resolvedCurrentMarked = current is null ? null : current with { IsCurrent = true };

        // Önümüzdeki 7 günün vakit tablosunu oluştur. // Build 7-day prayer schedule table.
        PrayerTimesDaySchedule[] weekly = Enumerable.Range(0, 7)
            .Select(offset => offset == 0
                ? new PrayerTimesDaySchedule(today, city.Name, markedToday)
                : offset == 1
                    ? tomorrowSchedule
                    : calculator.CalculateDay(city, today.AddDays(offset), settings))
            .ToArray();

        string hijriDate = calculator.FormatHijriDate(today);

        return new PrayerTimesSnapshot(
            city,
            now,
            resolvedCurrentMarked,
            resolvedNextMarked,
            remaining,
            progressPercent,
            markedToday,
            weekly,
            hijriDate,
            settings);
    }

    private static PrayerSettings ReadFromUserSettings()
    {
        var s = SettingsManager.Current;
        return new PrayerSettings(
            string.IsNullOrWhiteSpace(s.PrayerCityKey) ? "istanbul" : s.PrayerCityKey,
            s.TaskbarPrayerTimeEnabled,
            s.PrayerNotificationsEnabled,
            Math.Clamp(s.PrayerNotifyMinutesBefore, 0, 60),
            Math.Clamp(s.PrayerFajrOffsetMinutes, -30, 30),
            Math.Clamp(s.PrayerSunriseOffsetMinutes, -30, 30),
            Math.Clamp(s.PrayerDhuhrOffsetMinutes, -30, 30),
            Math.Clamp(s.PrayerAsrOffsetMinutes, -30, 30),
            Math.Clamp(s.PrayerMaghribOffsetMinutes, -30, 30),
            Math.Clamp(s.PrayerIshaOffsetMinutes, -30, 30));
    }

    private static void WriteToUserSettings(PrayerSettings settings)
    {
        var s = SettingsManager.Current;
        s.PrayerCityKey = PrayerCityCatalog.Resolve(settings.CityKey).Key;
        s.TaskbarPrayerTimeEnabled = settings.ShowInTaskbar;
        s.PrayerNotificationsEnabled = settings.EnableNotifications;
        s.PrayerNotifyMinutesBefore = Math.Clamp(settings.NotifyMinutesBefore, 0, 60);
        s.PrayerFajrOffsetMinutes = Math.Clamp(settings.FajrOffsetMinutes, -30, 30);
        s.PrayerSunriseOffsetMinutes = Math.Clamp(settings.SunriseOffsetMinutes, -30, 30);
        s.PrayerDhuhrOffsetMinutes = Math.Clamp(settings.DhuhrOffsetMinutes, -30, 30);
        s.PrayerAsrOffsetMinutes = Math.Clamp(settings.AsrOffsetMinutes, -30, 30);
        s.PrayerMaghribOffsetMinutes = Math.Clamp(settings.MaghribOffsetMinutes, -30, 30);
        s.PrayerIshaOffsetMinutes = Math.Clamp(settings.IshaOffsetMinutes, -30, 30);
        SettingsManager.SaveSettings();
    }
}
