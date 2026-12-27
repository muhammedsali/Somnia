// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Toolkit.Uwp.Notifications;
using NLog;
using System.Runtime.InteropServices;
using System.Windows;

namespace SomniaWPF.Classes;

[ComVisible(true)]
[Guid("79086E7F-0D65-4507-82B6-85F2288930D5")]
internal static class Notifications
{
    private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

    /// <summary>
    /// Handle toast notification activation
    /// </summary>
    public static void HandleNotificationActivation(ToastNotificationActivatedEventArgsCompat toastArgs)
    {
        try
        {
            // Obtain the arguments from the notification
            ToastArguments args = ToastArguments.Parse(toastArgs.Argument);

            // Check if the user clicked the notification
            if (args.TryGetValue("action", out string action))
            {
                switch (action)
                {
                    case "openSettings":
                        // Bildirimden ayarlar açıldığında tek SomniaWindow içindeki Sistem sayfasını açar.
                        // Opens System settings inside the unified SomniaWindow on notification activation.
                        Application.Current.Dispatcher.Invoke(() =>
                            SomniaWPF.Somnia.Views.SomniaWindow.ShowAndNavigateToPage(typeof(SomniaWPF.Pages.SystemPage)));
                        break;
                    case "openPrayerTimes":
                        // Ezan vakti bildirimine tıklandığında Somnia'yı doğrudan Ezan Vakitleri sayfasında açar.
                        // Opens Somnia directly to the Prayer Times page when clicking a prayer notification.
                        Application.Current.Dispatcher.Invoke(() =>
                            SomniaWPF.Somnia.Views.SomniaWindow.ShowAndNavigate(SomniaWPF.Somnia.Contracts.SomniaPageKey.PrayerTimes));
                        break;
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "Failed to handle notification activation");
        }
    }

    /// <summary>
    /// Show a Windows notification if the application is run for the first time or has been updated.
    /// </summary>
    /// <param name="lastKnownVersion"></param>
    /// <param name="currentVersion"></param>
    public static void ShowFirstOrUpdateNotification(string lastKnownVersion, string currentVersion)
    {
        if (string.IsNullOrEmpty(lastKnownVersion) || currentVersion == "debug")
        {
            return;
        }

        if (lastKnownVersion != currentVersion)
        {
            try
            {
                // updated app version
                new ToastContentBuilder()
                    .AddText(Application.Current.FindResource("UpdateToastTitle").ToString())
                    .AddText(string.Format(Application.Current.FindResource("UpdateToastMessage").ToString(), currentVersion))
                    .AddArgument("action", "openSettings")
                    .AddButton(new ToastButton()
                        .SetContent(Application.Current.FindResource("UpdateToastButton").ToString())
                        .AddArgument("action", "openSettings")
                        .SetBackgroundActivation())
                    .Show();

                Logger.Info($"Displayed update notification for {currentVersion}.");

                return;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Failed to show update notification");
                return;
            }
        }
    }

}