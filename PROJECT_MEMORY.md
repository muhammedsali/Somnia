# PROJECT_MEMORY — Somnia (FluentFlyout Altyapısı)

## Proje Amacı ve Durumu
- **Proje:** Somnia — Windows 11 için Local-First kişisel Jarvis komuta merkezi ve verimlilik masaüstü uygulaması. Mevcut FluentFlyout medya/görev çubuğu/sistem tepsisi altyapısı korunarak geliştirilmiştir.
- **GitHub Deposu:** `https://github.com/muhammedsali/Somnia.git` (`main` dalı)
- **Son Durum:** Jarvis Komuta Merkezi (Ana Sayfa), 8 gerçek yerli modüllü canlı Modül Kataloğu, tam `tr-TR` (`₺` ve Türkçe tarihler) biçimlendirme ve Local-First + Çift Yönlü Google Entegrasyonu (OAuth 2.0 Loopback + DPAPI + Calendar v3 / Tasks v1 / Drive v3) tamamlandı, 125/125 test ve canlı UI doğrulaması geçti.

## Teknoloji Yığını
- **.NET 10** (`net10.0-windows10.0.22000.0`, C# preview)
- **UI:** WPF + `unchihugo.WPF-UI` (4.4.3) + `MicaWPF` (6.3.2) + `WPF-UI.Tray` (4.3.0) + `CommunityToolkit.Mvvm` (8.4.2)
- **Veritabanı:** EF Core 10 + SQLite (`%LOCALAPPDATA%\Somnia\somnia.db`) — Migration: `GoogleSyncAndNativeModules`
- **Medya:** `Dubya.WindowsMediaController` (2.5.6) + `NAudio` (2.3.0) + `FluentFlyoutMediaBridge`
- **Google Entegrasyonu (Opt-in):** `Google.Apis.Auth` (1.80.0), `Google.Apis.Calendar.v3` (1.79.0.4358), `Google.Apis.Tasks.v1`, `Google.Apis.Drive.v3` (1.79.0.4357), `System.Security.Cryptography.ProtectedData` (11.0.1)
- **Test:** xUnit (`FluentFlyout.Tests` — 125 test)

## Önemli Mimari Kararlar (Doğrulanmış)
- **Tasarım Sistemi:** `Somnia/Resources/SomniaTheme.xaml` semantik modül vurgu tokenları + `Somnia/Views/Converters/SomniaConverters.cs` + `SomniaWindow` `XmlLanguage("tr-TR")`.
- **8 Gerçek Yerli Modül:** `notes`, `tasks`, `calendar`, `finance`, `water`, `focus` (Pomodoro), `habits` (Alışkanlık Takibi), `quicklinks` (Hızlı Komutlar). `OrbitService.ModulesChanged` olayı ile sol menü ve Ana Sayfa anlık senkronize edilir.
- **Google Senkronizasyonu (SOLID & Güvenli):** Tokenlar ve OAuth istemci bilgileri `DpapiDataProtectionService` ile `%LOCALAPPDATA%\Somnia\google-auth\` altında şifrelenir. Calendar (`RRULE`), Tasks (`@default`) ve Drive (`Somnia/Notlar/*.md` YAML frontmatter + checklist) servisleri ağ geçidi arayüzleri (`IGoogleCalendarGateway`, `IGoogleTasksGateway`, `IGoogleDriveGateway`) üzerinden Last-Write-Wins ile çalışır.
- **XAML İkon Güvenliği:** `SomniaLocalizationTests.AllSomniaXamlSymbolIconsAreValid` tüm XAML dosyalarındaki `SymbolRegular` değerlerini çalışma zamanından önce test eder.

## Önemli Komutlar
- Derleme: `dotnet build FluentFlyoutWPF\FluentFlyout.csproj`
- Test: `dotnet test FluentFlyout.Tests\FluentFlyout.Tests.csproj`
- Windows Kurulumu / Güncelleme: `Somnia-Kurulum.bat` veya `powershell -File installer\Install-Somnia.ps1` (kurulum dizini: `%LOCALAPPDATA%\Programs\Somnia`, Başlat Menüsü + Masaüstü kısayolu + Program Ekle/Kaldır + `--background` sessiz otomatik başlangıç)
- EF Migration: `dotnet ef migrations add <Ad> --project FluentFlyoutWPF\FluentFlyout.csproj --output-dir Somnia\Data\Migrations`
