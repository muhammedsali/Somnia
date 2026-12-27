// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Windows;
using System.Windows.Controls;
using SomniaWPF.Somnia.ViewModels;

namespace SomniaWPF.Somnia.Views.Pages;

// Ezan Vakitleri sayfası arka plan kodu; yalnızca yaşam döngüsü temizliğini yönetir.
// Code-behind for PrayerTimesPage; handles lifecycle cleanup cleanly without business logic.
public partial class PrayerTimesPage : Page
{
    public PrayerTimesPage()
    {
        InitializeComponent();
    }

    private void PrayerTimesPage_Unloaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is PrayerTimesViewModel viewModel)
        {
            viewModel.Dispose();
        }
    }
}
