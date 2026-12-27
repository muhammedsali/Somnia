// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Services.Interfaces;
using Wpf.Ui.Controls;

namespace SomniaWPF.Somnia.ViewModels;

// Bildirim hatırlatma süresi seçim öğesi. // Notification lead-time selector option.
public sealed record PrayerNotifyLeadOption(int Minutes, string Label);

// Günlük 6 vakit kartı için arayüz modeli. // UI display card model for each of the 6 daily prayer times.
public sealed record PrayerCardItem(
    PrayerName Name,
    string DisplayName,
    string FormattedTime,
    SymbolRegular IconSymbol,
    string StatusLabel,
    string Subtitle,
    bool IsCurrent,
    bool IsNext,
    bool IsPassed);

// 7 günlük namaz vakti takvim satırı. // Row display model for the 7-day prayer schedule table.
public sealed record PrayerWeeklyRow(
    string DayLabel,
    bool IsToday,
    string Fajr,
    string Sunrise,
    string Dhuhr,
    string Asr,
    string Maghrib,
    string Isha);

// Ezan Vakitleri modül sayfasının ViewModel katmanı (canlı geri sayım, şehir ve temkin yönetimi).
// ViewModel layer for the Prayer Times page (live countdown, city selection, and calibration offsets).
public partial class PrayerTimesViewModel : ObservableObject, IDisposable
{
    private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");
    private readonly IPrayerTimesService prayerTimesService;
    private readonly DispatcherTimer? countdownTimer;
    private PrayerTimesSnapshot? lastSnapshot;
    private bool suppressSave;
    private bool disposed;

    public PrayerTimesViewModel(IPrayerTimesService prayerTimesService, bool enableTimer = true)
    {
        this.prayerTimesService = prayerTimesService ?? throw new ArgumentNullException(nameof(prayerTimesService));
        Cities = prayerTimesService.GetCities();
        NotifyLeadOptions =
        [
            new(0, "Tam vaktinde"),
            new(5, "5 dk önce"),
            new(10, "10 dk önce"),
            new(15, "15 dk önce"),
            new(30, "30 dk önce")
        ];

        this.prayerTimesService.SettingsChanged += OnExternalSettingsChanged;

        if (enableTimer)
        {
            countdownTimer = new DispatcherTimer(DispatcherPriority.Normal)
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            countdownTimer.Tick += (_, _) => TickCountdown();
            countdownTimer.Start();
        }
    }

    public IReadOnlyList<PrayerCityInfo> Cities { get; }

    public IReadOnlyList<PrayerNotifyLeadOption> NotifyLeadOptions { get; }

    [ObservableProperty]
    private string selectedCityKey = "istanbul";

    [ObservableProperty]
    private string cityDisplayName = "İstanbul";

    [ObservableProperty]
    private string gregorianDateText = string.Empty;

    [ObservableProperty]
    private string hijriDateText = string.Empty;

    [ObservableProperty]
    private string currentPrayerName = string.Empty;

    [ObservableProperty]
    private string nextPrayerName = string.Empty;

    [ObservableProperty]
    private string nextPrayerTimeText = string.Empty;

    [ObservableProperty]
    private string digitalCountdownText = "00:00:00";

    [ObservableProperty]
    private string compactRemainingText = string.Empty;

    [ObservableProperty]
    private double progressPercent;

    [ObservableProperty]
    private string heroBadgeText = "SIRADAKİ VAKİT";

    [ObservableProperty]
    private IReadOnlyList<PrayerCardItem> todayCards = [];

    [ObservableProperty]
    private IReadOnlyList<PrayerWeeklyRow> weeklyRows = [];

    [ObservableProperty]
    private bool showInTaskbar = true;

    [ObservableProperty]
    private bool enableNotifications = true;

    [ObservableProperty]
    private int notifyMinutesBefore = 10;

    [ObservableProperty]
    private int fajrOffsetMinutes;

    [ObservableProperty]
    private int sunriseOffsetMinutes;

    [ObservableProperty]
    private int dhuhrOffsetMinutes;

    [ObservableProperty]
    private int asrOffsetMinutes;

    [ObservableProperty]
    private int maghribOffsetMinutes;

    [ObservableProperty]
    private int ishaOffsetMinutes;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private bool hasStatusMessage;

    // Tüm ezan vakitlerini ve kullanıcı tercihlerini yeniden yükler.
    // Reloads all prayer times and persisted preferences from the service.
    public void Refresh(DateTime? nowOverride = null)
    {
        PrayerTimesSnapshot snapshot = prayerTimesService.GetSnapshot(nowOverride);
        ApplySnapshot(snapshot, syncSettingsToControls: true);
    }

    partial void OnSelectedCityKeyChanged(string value)
    {
        if (suppressSave || string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        SaveCurrentSettings($"Şehir \"{prayerTimesService.ResolveCity(value).Name}\" olarak güncellendi.");
    }

    partial void OnShowInTaskbarChanged(bool value)
    {
        if (suppressSave) return;
        SaveCurrentSettings(value
            ? "Ezan vakti sol alt görev çubuğunda etkinleştirildi."
            : "Ezan vakti görev çubuğundan gizlendi.");
    }

    partial void OnEnableNotificationsChanged(bool value)
    {
        if (suppressSave) return;
        SaveCurrentSettings(value
            ? "Ezan vakti hatırlatma bildirimleri açıldı."
            : "Ezan vakti bildirimleri kapatıldı.");
    }

    partial void OnNotifyMinutesBeforeChanged(int value)
    {
        if (suppressSave) return;
        SaveCurrentSettings();
    }

    // Temkin dakika sapmalarını -1 / +1 adımla ayarlama komutu.
    // Command to increment or decrement an individual prayer's minute offset.
    [RelayCommand]
    private void AdjustOffset(string? parameter)
    {
        if (string.IsNullOrWhiteSpace(parameter))
        {
            return;
        }

        string[] parts = parameter.Split(':');
        if (parts.Length != 2 || !int.TryParse(parts[1], out int delta))
        {
            return;
        }

        switch (parts[0])
        {
            case "Fajr": FajrOffsetMinutes = Math.Clamp(FajrOffsetMinutes + delta, -30, 30); break;
            case "Sunrise": SunriseOffsetMinutes = Math.Clamp(SunriseOffsetMinutes + delta, -30, 30); break;
            case "Dhuhr": DhuhrOffsetMinutes = Math.Clamp(DhuhrOffsetMinutes + delta, -30, 30); break;
            case "Asr": AsrOffsetMinutes = Math.Clamp(AsrOffsetMinutes + delta, -30, 30); break;
            case "Maghrib": MaghribOffsetMinutes = Math.Clamp(MaghribOffsetMinutes + delta, -30, 30); break;
            case "Isha": IshaOffsetMinutes = Math.Clamp(IshaOffsetMinutes + delta, -30, 30); break;
            default: return;
        }

        SaveCurrentSettings();
    }

    // Tüm temkin dakika sapmalarını sıfırlar. // Resets all per-prayer calibration offsets back to zero.
    [RelayCommand]
    private void ResetOffsets()
    {
        suppressSave = true;
        try
        {
            FajrOffsetMinutes = 0;
            SunriseOffsetMinutes = 0;
            DhuhrOffsetMinutes = 0;
            AsrOffsetMinutes = 0;
            MaghribOffsetMinutes = 0;
            IshaOffsetMinutes = 0;
        }
        finally
        {
            suppressSave = false;
        }

        SaveCurrentSettings("Tüm dakika kalibrasyonları Diyanet varsayılanına sıfırlandı.");
    }

    private void SaveCurrentSettings(string? feedback = null)
    {
        PrayerSettings updated = new(
            SelectedCityKey,
            ShowInTaskbar,
            EnableNotifications,
            Math.Clamp(NotifyMinutesBefore, 0, 60),
            Math.Clamp(FajrOffsetMinutes, -30, 30),
            Math.Clamp(SunriseOffsetMinutes, -30, 30),
            Math.Clamp(DhuhrOffsetMinutes, -30, 30),
            Math.Clamp(AsrOffsetMinutes, -30, 30),
            Math.Clamp(MaghribOffsetMinutes, -30, 30),
            Math.Clamp(IshaOffsetMinutes, -30, 30));

        _ = prayerTimesService.SaveSettingsAsync(updated);
        ApplySnapshot(prayerTimesService.GetSnapshot(), syncSettingsToControls: false);

        if (!string.IsNullOrWhiteSpace(feedback))
        {
            StatusMessage = feedback;
            HasStatusMessage = true;
        }
    }

    private void TickCountdown()
    {
        if (disposed)
        {
            return;
        }

        DateTime now = DateTime.Now;
        if (lastSnapshot is null ||
            now >= lastSnapshot.NextPrayer.Time ||
            DateOnly.FromDateTime(now) != DateOnly.FromDateTime(lastSnapshot.Now))
        {
            ApplySnapshot(prayerTimesService.GetSnapshot(now), syncSettingsToControls: false);
            return;
        }

        TimeSpan remaining = lastSnapshot.NextPrayer.Time - now;
        if (remaining < TimeSpan.Zero)
        {
            remaining = TimeSpan.Zero;
        }

        DateTime previousTime = lastSnapshot.CurrentPrayer?.Time ?? now;
        double totalWindowSeconds = (lastSnapshot.NextPrayer.Time - previousTime).TotalSeconds;
        double elapsedSeconds = (now - previousTime).TotalSeconds;
        double progress = totalWindowSeconds > 0
            ? Math.Clamp(Math.Round((elapsedSeconds / totalWindowSeconds) * 100.0, 1), 0.0, 100.0)
            : 0.0;

        PrayerTimesSnapshot ticked = lastSnapshot with
        {
            Now = now,
            TimeRemaining = remaining,
            ProgressPercent = progress
        };

        string previousCompact = CompactRemainingText;
        lastSnapshot = ticked;
        DigitalCountdownText = ticked.DigitalCountdownText;
        CompactRemainingText = ticked.CompactRemainingText;
        ProgressPercent = ticked.ProgressPercent;

        // Dakika değiştiğinde sıradaki vakit kartının alt bilgisini de canlı güncelle.
        // Sync the next-prayer card subtitle whenever the minute-level remaining label changes.
        if (!string.Equals(previousCompact, CompactRemainingText, StringComparison.Ordinal))
        {
            TodayCards = ticked.TodayEntries
                .Select(entry => BuildPrayerCard(entry, CompactRemainingText))
                .ToArray();
        }
    }

    private void ApplySnapshot(PrayerTimesSnapshot snapshot, bool syncSettingsToControls)
    {
        lastSnapshot = snapshot;

        if (syncSettingsToControls)
        {
            suppressSave = true;
            try
            {
                SelectedCityKey = snapshot.City.Key;
                ShowInTaskbar = snapshot.Settings.ShowInTaskbar;
                EnableNotifications = snapshot.Settings.EnableNotifications;
                NotifyMinutesBefore = snapshot.Settings.NotifyMinutesBefore;
                FajrOffsetMinutes = snapshot.Settings.FajrOffsetMinutes;
                SunriseOffsetMinutes = snapshot.Settings.SunriseOffsetMinutes;
                DhuhrOffsetMinutes = snapshot.Settings.DhuhrOffsetMinutes;
                AsrOffsetMinutes = snapshot.Settings.AsrOffsetMinutes;
                MaghribOffsetMinutes = snapshot.Settings.MaghribOffsetMinutes;
                IshaOffsetMinutes = snapshot.Settings.IshaOffsetMinutes;
            }
            finally
            {
                suppressSave = false;
            }
        }

        CityDisplayName = snapshot.City.Name;
        HeroBadgeText = $"SIRADAKİ VAKİT • {snapshot.City.Name.ToUpper(TurkishCulture)}";
        GregorianDateText = snapshot.Now.ToString("d MMMM yyyy, dddd", TurkishCulture);
        HijriDateText = snapshot.HijriDateText;
        CurrentPrayerName = snapshot.CurrentPrayer?.DisplayName ?? "İmsak";
        NextPrayerName = snapshot.NextPrayer.DisplayName;
        NextPrayerTimeText = snapshot.NextPrayer.FormattedTime;
        DigitalCountdownText = snapshot.DigitalCountdownText;
        CompactRemainingText = snapshot.CompactRemainingText;
        ProgressPercent = snapshot.ProgressPercent;

        TodayCards = snapshot.TodayEntries
            .Select(entry => BuildPrayerCard(entry, snapshot.CompactRemainingText))
            .ToArray();

        DateOnly today = DateOnly.FromDateTime(snapshot.Now);
        WeeklyRows = snapshot.WeeklySchedule
            .Select(day => new PrayerWeeklyRow(
                day.Date == today
                    ? $"Bugün ({day.Date.ToDateTime(TimeOnly.MinValue).ToString("d MMM", TurkishCulture)})"
                    : day.Date.ToDateTime(TimeOnly.MinValue).ToString("d MMM ddd", TurkishCulture),
                day.Date == today,
                FindTime(day, PrayerName.Fajr),
                FindTime(day, PrayerName.Sunrise),
                FindTime(day, PrayerName.Dhuhr),
                FindTime(day, PrayerName.Asr),
                FindTime(day, PrayerName.Maghrib),
                FindTime(day, PrayerName.Isha)))
            .ToArray();
    }

    private static PrayerCardItem BuildPrayerCard(PrayerTimeEntry entry, string nextRemainingText)
    {
        SymbolRegular icon = entry.Name switch
        {
            PrayerName.Fajr => SymbolRegular.WeatherMoon24,
            PrayerName.Sunrise => SymbolRegular.WeatherSunnyLow24,
            PrayerName.Dhuhr => SymbolRegular.WeatherSunny24,
            PrayerName.Asr => SymbolRegular.WeatherPartlyCloudyDay24,
            PrayerName.Maghrib => SymbolRegular.WeatherSunnyLow24,
            PrayerName.Isha => SymbolRegular.WeatherMoon24,
            _ => SymbolRegular.Clock24
        };

        string statusLabel;
        string subtitle;
        if (entry.IsNext)
        {
            statusLabel = "Sıradaki";
            subtitle = nextRemainingText;
        }
        else if (entry.IsCurrent)
        {
            statusLabel = "Şu An";
            subtitle = "Aktif vakit";
        }
        else if (entry.IsPassed)
        {
            statusLabel = "Geçti";
            subtitle = "Tamamlandı";
        }
        else
        {
            statusLabel = "Yaklaşan";
            subtitle = "Bugün";
        }

        return new PrayerCardItem(
            entry.Name,
            entry.DisplayName,
            entry.FormattedTime,
            icon,
            statusLabel,
            subtitle,
            entry.IsCurrent,
            entry.IsNext,
            entry.IsPassed);
    }

    private static string FindTime(PrayerTimesDaySchedule day, PrayerName name) =>
        day.Entries.FirstOrDefault(e => e.Name == name)?.FormattedTime ?? "--:--";

    private void OnExternalSettingsChanged()
    {
        if (disposed)
        {
            return;
        }

        if (System.Windows.Application.Current?.Dispatcher is { } dispatcher)
        {
            _ = dispatcher.InvokeAsync(() => Refresh());
        }
        else
        {
            Refresh();
        }
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        countdownTimer?.Stop();
        prayerTimesService.SettingsChanged -= OnExternalSettingsChanged;
    }
}
