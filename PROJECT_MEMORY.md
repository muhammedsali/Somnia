# PROJECT_MEMORY — Somnia (Somnia Altyapısı)

## Proje Amacı ve Durumu
- **Proje:** Somnia — Windows 11 için Local-First kişisel Jarvis komuta merkezi ve verimlilik masaüstü uygulaması. Mevcut Somnia medya/görev çubuğu/sistem tepsisi altyapısı korunarak geliştirilmiştir.
- **GitHub Deposu:** `https://github.com/muhammedsali/Somnia.git` (`main` dalı)
- **Son Durum:** Modern aurora squircle Somnia logosu (karma BMP-DIB + PNG `.ico` ve hash'li önbellek kırmalı kurulum), 3 tema sistemi (**RGB Dalga** [hareketli RGB klavye dalga arka planı], **Beyaz**, **Siyah**), tüm premium kilitlerinin ve `PREMIUM` rozetlerinin kaldırılması, **Akrilik Bulanıklık Opaklığı** aktivasyonu, **Uygulama Filtreleme** kaldırılması, ayar sayfalarının tam Türkçe yerelleştirmesi, **Google Keep Takeout (`.zip`/`.json`) içe aktarma + kontrol listesi kart önizlemesi + renk paleti**, sıfır kaymalı başlık çubuğu geri tuşu + küçültülebilir sol menü ve **Ezan Vakitleri (`prayer`) modülü + sol alt görev çubuğu canlı geri sayımı** tamamlandı; 143/143 test ve canlı ekran görüntüsü doğrulaması geçti, `%LOCALAPPDATA%\Programs\Somnia` Release kurulumu güncellendi.

## Teknoloji Yığını
- **.NET 10** (`net10.0-windows10.0.22000.0`, C# preview)
- **UI:** WPF + `unchihugo.WPF-UI` (4.4.3) + `MicaWPF` (6.3.2) + `WPF-UI.Tray` (4.3.0) + `CommunityToolkit.Mvvm` (8.4.2)
- **Veritabanı:** EF Core 10 + SQLite (`%LOCALAPPDATA%\Somnia\somnia.db`) — Migration: `GoogleSyncAndNativeModules`
- **Medya:** `Dubya.WindowsMediaController` (2.5.6) + `NAudio` (2.3.0) + `SomniaMediaBridge`
- **Google Entegrasyonu (Opt-in):** `Google.Apis.Auth` (1.80.0), `Google.Apis.Calendar.v3` (1.79.0.4358), `Google.Apis.Tasks.v1`, `Google.Apis.Drive.v3` (1.79.0.4357), `System.Security.Cryptography.ProtectedData` (11.0.1)
- **Test:** xUnit (`Somnia.Tests` — 143 test)

## Önemli Mimari Kararlar (Doğrulanmış)
- **Tasarım Sistemi & 3 Tema:** `Somnia/Theming/SomniaThemeMode.cs`, `IRgbWavePaletteCalculator` / `RgbWavePaletteCalculator` ve `Somnia/Views/Controls/RgbWaveBackground.xaml` ile tüm pencerelere yayılan **RGB Dalga** (varsayılan, `0`), **Beyaz** (`1`) ve **Siyah** (`2`) tema mimarisi + üst çubuk hızlı tema geçişi (`QuickThemeToggleButton`) + `Somnia/Resources/SomniaTheme.xaml`.
- **Premium Kilitleri & Akrilik Opaklık:** `LicenseManager.IsPremiumUnlocked` tüm derlemelerde koşulsuz `true`; `WindowBlurHelper` ve `MainWindow` üzerinden `AcrylicBlurOpacity` (0–255) doğrudan DWM akrilik efektine uygulanır. `AppFiltering` UI girişleri ayar sayfalarından kaldırıldı.
- **9 Gerçek Yerli Modül:** `notes`, `tasks`, `calendar`, `finance`, `water`, `prayer` (Ezan Vakitleri — 81 il + uluslararası şehir, Diyanet uyumlu %100 çevrimdışı astronomik hesaplama, 7 günlük takvim, ±30 dk temkin kalibrasyonu ve Windows Toast bildirimi), `focus` (Pomodoro), `habits` (Alışkanlık Takibi), `quicklinks` (Hızlı Komutlar). `OrbitService.ModulesChanged` olayı ile sol menü ve Ana Sayfa anlık senkronize edilir; `SomniaDatabaseInitializer` yükseltmelerde dolu yuvalarla çakışmadan ilk boş yuvaya atama yapar.
- **Görev Çubuğu Ezan Vakti Entegrasyonu:** `TaskbarWidgetControl` ve `TaskbarWindow`, sol alt görev çubuğunda **solda sabit ezan vakti geri sayımı, sağda medya kapsülü** (medya kapalı/gizliyken yalnızca ezan vakti) şeklinde canlı gösterim sunar (`PrayerTimesService.Shared` üzerinden anlık senkron); ezan alanına tıklandığında `SomniaWindow.ShowAndNavigate(SomniaPageKey.PrayerTimes)` ile doğrudan Ezan Vakitleri sayfasını açar.
- **Google Senkronizasyonu (SOLID & Güvenli):** Tokenlar ve OAuth istemci bilgileri `DpapiDataProtectionService` ile `%LOCALAPPDATA%\Somnia\google-auth\` altında şifrelenir. Calendar (`RRULE`), Tasks (`@default`) ve Drive (`Somnia/Notlar/*.md` YAML frontmatter + checklist) servisleri ağ geçidi arayüzleri (`IGoogleCalendarGateway`, `IGoogleTasksGateway`, `IGoogleDriveGateway`) üzerinden Last-Write-Wins ile çalışır.
- **XAML İkon Güvenliği:** `SomniaLocalizationTests.AllSomniaXamlSymbolIconsAreValid` tüm XAML dosyalarındaki `SymbolRegular` değerlerini çalışma zamanından önce test eder.

## Önemli Komutlar
- Derleme: `dotnet build SomniaWPF\Somnia.csproj`
- Test: `dotnet test Somnia.Tests\Somnia.Tests.csproj`
- Windows Kurulumu / Güncelleme: `Somnia-Kurulum.bat` veya `powershell -File installer\Install-Somnia.ps1` (kurulum dizini: `%LOCALAPPDATA%\Programs\Somnia`, Başlat Menüsü + Masaüstü kısayolu + Program Ekle/Kaldır + `--background` sessiz otomatik başlangıç)
- EF Migration: `dotnet ef migrations add <Ad> --project SomniaWPF\Somnia.csproj --output-dir Somnia\Data\Migrations`
