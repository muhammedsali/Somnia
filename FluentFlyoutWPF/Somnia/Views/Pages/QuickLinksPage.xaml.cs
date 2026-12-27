using System.Windows;
using System.Windows.Controls;
using FluentFlyoutWPF.Somnia.ViewModels;
using Microsoft.Win32;

namespace FluentFlyoutWPF.Somnia.Views.Pages;

// Hızlı Komutlar sayfası arka plan kodu; klasör seçici diyalog desteği sağlar. // Code-behind for Quick Links page providing folder picker dialog support.
public partial class QuickLinksPage : Page
{
    public QuickLinksPage()
    {
        InitializeComponent();
    }

    private void BrowseFolder_Click(object sender, RoutedEventArgs e)
    {
        OpenFolderDialog dialog = new()
        {
            Title = "Kısayol klasörü seçin"
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true && DataContext is QuickLinksViewModel vm)
        {
            vm.NewTarget = dialog.FolderName;
            if (string.IsNullOrWhiteSpace(vm.NewTitle))
            {
                vm.NewTitle = dialog.SafeFolderName;
            }

            vm.NewIcon = "Folder";
            vm.NewCategory = "Klasörler";
        }
    }
}
