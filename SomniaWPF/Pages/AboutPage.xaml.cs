// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Classes.Settings;
using SomniaWPF.ViewModels;
using System.Windows.Controls;
namespace SomniaWPF.Pages;

public partial class AboutPage : Page
{
    public AboutViewModel AboutViewModel { get; } = new();
    public UserSettings UserSettings => SettingsManager.Current;

    public AboutPage()
    {
        InitializeComponent();
        DataContext = this;
    }
}