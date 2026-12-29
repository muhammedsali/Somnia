// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Windows.Controls;
using System.Windows.Input;
using SomniaWPF.Somnia.ViewModels;

namespace SomniaWPF.Somnia.Views.Pages;

// Outlook To Do tarzı Görevler sayfası arka plan kodu; yalnızca klavye Enter kısayollarını ViewModel'e iletir.
// Code-behind for Outlook To Do Tasks page; routes Enter key shortcuts cleanly to ViewModel commands.
public partial class TasksPage : Page
{
    public TasksPage()
    {
        InitializeComponent();
    }

    private TasksViewModel? ViewModel => DataContext as TasksViewModel;

    private void QuickTaskTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && ViewModel is not null)
        {
            e.Handled = true;
            _ = ViewModel.QuickAddTaskCommand.ExecuteAsync(null);
        }
    }

    private void NewListTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && ViewModel is not null)
        {
            e.Handled = true;
            _ = ViewModel.CreateCustomListCommand.ExecuteAsync(null);
        }
    }
}
