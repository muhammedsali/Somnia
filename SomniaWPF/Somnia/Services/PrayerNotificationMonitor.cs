// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Windows.Threading;
using Microsoft.Toolkit.Uwp.Notifications;
using NLog;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Services.Interfaces;

namespace SomniaWPF.Somnia.Services;

// Yaklaşan ezan vakitlerini arka planda izleyip Windows masaüstü bildirimi (Toast) gönderen servis.
// Background monitor checking upcoming prayer times and dispatching Windows Toast notifications.
public sealed class PrayerNotificationMonitor : IDisposable
{
    private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
    private readonly IPrayerTimesService prayerTimesService;
    private readonly DispatcherTimer timer;
    private readonly HashSet<string> notifiedKeys = new(StringComparer.Ordinal);
    private DateOnly lastTrackedDate = DateOnly.FromDateTime(DateTime.Now);
    private bool disposed;

    public PrayerNotificationMonitor(IPrayerTimesService prayerTimesService)
    {
        this.prayerTimesService = prayerTimesService ?? throw new ArgumentNullException(nameof(prayerTimesService));
        timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(30)
        };
        timer.Tick += (_, _) => CheckAndNotify();
    }

    // İzleyiciyi başlatır ve ilk kontrolü yapar. // Starts the monitor and runs an initial check.
    public void Start()
    {
        if (disposed)
        {
            return;
        }

        CheckAndNotify();
        timer.Start();
    }

    // Yaklaşan vakit eşik değerine girdiyse günde vakit başına tek bildirim gönderir.
    // Dispatches at most one toast notification per prayer per day when within the configured lead window.
    internal void CheckAndNotify(DateTime? nowOverride = null)
    {
        try
        {
            PrayerTimesSnapshot snapshot = prayerTimesService.GetSnapshot(nowOverride);
            if (!snapshot.Settings.EnableNotifications)
            {
                return;
            }

            DateOnly currentDate = DateOnly.FromDateTime(snapshot.Now);
            if (currentDate != lastTrackedDate)
            {
                notifiedKeys.Clear();
                lastTrackedDate = currentDate;
            }

            // Güneş vakti namaz vakti olmadığı için bildirim yalnızca 5 vakit ezan için gönderilir.
            // Sunrise is not a prayer call; notifications target the 5 obligatory prayers.
            if (snapshot.NextPrayer.Name == PrayerName.Sunrise)
            {
                return;
            }

            int leadMinutes = Math.Clamp(snapshot.Settings.NotifyMinutesBefore, 0, 60);
            double remainingMinutes = snapshot.TimeRemaining.TotalMinutes;
            double upperThreshold = leadMinutes == 0 ? 1.0 : leadMinutes + 0.5;

            if (remainingMinutes < 0 || remainingMinutes > upperThreshold)
            {
                return;
            }

            string key = $"{snapshot.NextPrayer.Time:yyyy-MM-dd}|{snapshot.NextPrayer.Name}";
            if (!notifiedKeys.Add(key))
            {
                return;
            }

            string title = $"{snapshot.NextPrayer.DisplayName} Vakti Yaklaşıyor";
            string body = remainingMinutes <= 1.0
                ? $"{snapshot.City.Name} için {snapshot.NextPrayer.DisplayName} vakti girdi ({snapshot.NextPrayer.FormattedTime})."
                : $"{snapshot.City.Name} için {snapshot.NextPrayer.DisplayName} vaktine {snapshot.CompactRemainingText} ({snapshot.NextPrayer.FormattedTime}).";

            ShowToast(title, body);
        }
        catch (Exception ex)
        {
            Logger.Warn(ex, "Prayer notification monitor check failed.");
        }
    }

    private static void ShowToast(string title, string body)
    {
        new ToastContentBuilder()
            .AddText(title)
            .AddText(body)
            .AddArgument("action", "openPrayerTimes")
            .AddButton(new ToastButton()
                .SetContent("Vakitleri Aç")
                .AddArgument("action", "openPrayerTimes")
                .SetBackgroundActivation())
            .Show();

        Logger.Info("Displayed prayer time toast notification: {Title}", title);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        timer.Stop();
    }
}
