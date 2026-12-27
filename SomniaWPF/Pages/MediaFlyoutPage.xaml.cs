// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Classes.Settings;
using System.Windows.Controls;

namespace SomniaWPF.Pages;

// Medya açılır penceresi ayar sayfasının etkileşim mantığı.
// Code-behind for the Media Flyout settings page.
public partial class MediaFlyoutPage : Page
{
    public MediaFlyoutPage()
    {
        InitializeComponent();
        DataContext = SettingsManager.Current;
    }
}
