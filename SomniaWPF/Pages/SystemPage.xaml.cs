// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Classes.Settings;
using SomniaWPF.Classes.Utils;
using SomniaWPF.Somnia.Views;
using Microsoft.Win32;
using NLog;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using MessageBox = Wpf.Ui.Controls.MessageBox;

namespace SomniaWPF.Pages;

// Sistem ayarları sayfasının etkileşim ve yedekleme mantığı.
// Code-behind for System settings page interactions, startup registration, and backup/restore.
public partial class SystemPage : Page
{
    private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

    public SystemPage()
    {
        InitializeComponent();
        DataContext = SettingsManager.Current;
        UpdateMonitorList();
    }

    private void StartupSwitch_Click(object sender, RoutedEventArgs e)
    {
        SetStartup(StartupSwitch.IsChecked ?? false);
    }

    private void SetStartup(bool enable)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
            if (key == null)
            {
                return;
            }

            const string appName = "Somnia";
            string? executablePath = Environment.ProcessPath;

            if (enable)
            {
                if (File.Exists(executablePath))
                {
                    // Windows açılışında pencere açmadan arka planda sistem tepsisinde başlatır.
                    // Starts silently in the system tray on Windows login without popping up a window.
                    key.SetValue(appName, Somnia.Launch.SomniaLaunchRequest.BuildStartupCommand(executablePath));
                }
                else
                {
                    throw new FileNotFoundException("Uygulama çalıştırılabilir dosyası bulunamadı.");
                }
            }
            else if (key.GetValue(appName) != null)
            {
                key.DeleteValue(appName, false);
            }
        }
        catch (Exception ex)
        {
            MessageBox messageBox = new()
            {
                Title = FindText("DialogErrorTitle", "Hata"),
                Content = $"{FindText("StartupSetFailedPrefix", "Başlangıç ayarı yapılamadı:")} {ex.Message}",
                CloseButtonText = FindText("DialogOkButton", "Tamam"),
            };

            _ = messageBox.ShowDialogAsync();
        }
    }

    private void StartupHyperlink_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        e.Handled = true;
    }

    private void ToggleSwitch_Click(object sender, RoutedEventArgs e)
    {
        bool isHidden = NIconHideSwitch.IsChecked ?? false;

        if (Application.Current.MainWindow is not MainWindow mainWindow)
        {
            return;
        }

        if (!isHidden)
        {
            mainWindow.nIcon.Visibility = Visibility.Visible;
            mainWindow.nIcon.Register();
        }
        else
        {
            mainWindow.nIcon.Unregister();
            mainWindow.nIcon.Visibility = Visibility.Collapsed;
        }
    }

    private void UpdateMonitorList()
    {
        MonitorUtil.UpdateMonitorList(
            FlyoutSelectedMonitorComboBox,
            () => SettingsManager.Current.FlyoutSelectedMonitor,
            value => SettingsManager.Current.FlyoutSelectedMonitor = value);
    }

    private void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        SaveFileDialog saveFileDialog = new()
        {
            FileName = $"Somnia_Ayarlar_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}",
            DefaultExt = ".xml",
            Filter = FindText("XmlFileFilter", "XML Dosyaları (*.xml)|*.xml|Tüm Dosyalar (*.*)|*.*")
        };

        if (saveFileDialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            SettingsManager.SaveSettings(saveFileDialog.FileName);

            MessageBox messageBox = new()
            {
                Title = FindText("ExportSuccessful", "Dışa Aktarma Başarılı"),
                Content = FindText("SettingsExportedSuccessfully", "Ayarlar başarıyla dışa aktarıldı!"),
                CloseButtonText = FindText("DialogOkButton", "Tamam"),
            };

            _ = messageBox.ShowDialogAsync();
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "Error exporting settings");

            MessageBox messageBox = new()
            {
                Title = FindText("ExportFailed", "Dışa Aktarma Başarısız"),
                Content = FindText("FailedToExportSettings", "Ayarlar dışa aktarılamadı."),
                CloseButtonText = FindText("DialogOkButton", "Tamam"),
            };

            _ = messageBox.ShowDialogAsync();
        }
    }

    private async void ImportButton_Click(object sender, RoutedEventArgs e)
    {
        OpenFileDialog openFileDialog = new()
        {
            DefaultExt = ".xml",
            Filter = FindText("XmlFileFilter", "XML Dosyaları (*.xml)|*.xml|Tüm Dosyalar (*.*)|*.*")
        };

        if (openFileDialog.ShowDialog() != true)
        {
            return;
        }

        MessageBox confirmBox = new()
        {
            Title = FindText("ImportSettings", "Ayarları İçe Aktar"),
            Content = FindText("ImportSettingsWarning", "Bu işlem mevcut tüm ayarlarınızı değiştirecektir. Devam etmek istiyor musunuz?"),
            CloseButtonText = FindText("DialogNoButton", "Hayır"),
            SecondaryButtonText = FindText("DialogYesButton", "Evet"),
        };

        Wpf.Ui.Controls.MessageBoxResult result = await confirmBox.ShowDialogAsync();
        if (result != Wpf.Ui.Controls.MessageBoxResult.Secondary)
        {
            return;
        }

        try
        {
            SettingsManager.RestoreSettings(openFileDialog.FileName);
            SettingsManager.SaveSettings();

            MessageBox messageBox = new()
            {
                Title = FindText("ImportSuccessful", "İçe Aktarma Başarılı"),
                Content = FindText("SettingsImportedSuccessfully", "Ayarlar başarıyla içe aktarıldı!"),
                CloseButtonText = FindText("DialogOkButton", "Tamam"),
            };

            _ = messageBox.ShowDialogAsync();

            // Değişiklikleri uygulamak için uygulamayı yeniden başlat.
            // Restart the application to apply imported settings cleanly.
            string? processPath = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName;
            Application.Current.Shutdown();
            if (!string.IsNullOrWhiteSpace(processPath))
            {
                Process.Start(processPath);
            }
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "Error importing settings");

            MessageBox messageBox = new()
            {
                Title = FindText("ImportFailed", "İçe Aktarma Başarısız"),
                Content = FindText("FailedToImportSettings", "Ayarlar içe aktarılamadı."),
                CloseButtonText = FindText("DialogOkButton", "Tamam"),
            };

            _ = messageBox.ShowDialogAsync();
        }
    }

    private void Advanced_Click(object sender, RoutedEventArgs e)
    {
        // Somnia ana penceresi açıksa doğrudan orada aç; değilse SettingsWindow içinde aç.
        // Navigate inside the active Somnia window when open, otherwise fall back to SettingsWindow.
        if (!SomniaWindow.TryNavigateToSubPage(typeof(AdvancedPage)))
        {
            SettingsWindow.NavigateToPage(typeof(AdvancedPage));
        }
    }

    private static string FindText(string resourceKey, string fallback) =>
        Application.Current.TryFindResource(resourceKey)?.ToString() ?? fallback;
}
