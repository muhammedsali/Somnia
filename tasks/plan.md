# Uygulama Planı: Somnia Jarvis Komuta Merkezi, Modül Kataloğu & Google Entegrasyonu

## Genel Bakış
Somnia (.NET 10 WPF + WPF-UI + EF Core SQLite + FluentFlyout), mevcut FluentFlyout medya/görev çubuğu/sistem tepsisi altyapısını bozmadan; kişisel **Jarvis Komuta Merkezi** deneyimine, eksiksiz çalışan **8 gerçek yerel modüllü Modül Kataloğu** sistemine ve **Local-First + Çift Yönlü Google Entegrasyonu**na (OAuth 2.0 Loopback + DPAPI + Calendar v3 / Tasks v1 / Drive v3) yükseltilecektir.

## Mimari Kararlar (SOLID & Güvenlik)
- **Dependency Inversion & Test Edilebilirlik:** Tüm servisler ve Google API ağ geçitleri arayüzler (`IGoogleAuthService`, `IGoogleCalendarGateway`, `IGoogleTasksGateway`, `IGoogleDriveGateway`, `IDataProtectionService`, `IMediaSessionBridge`, `IFocusService`, `IHabitsService`, `IQuickLinksService`) arkasına alınır; böylece hem Last-Write-Wins senkronizasyonu hem RRULE dönüşümü hem de ViewModel mantığı ağ erişimi olmadan birim testleriyle doğrulanır.
- **Tasarım Sistemi & tr-TR Yerelleştirme:** `Somnia/Resources/SomniaTheme.xaml` içerisinde semantik renk fırçaları ve kart stilleri tanımlanır (sayfa XAML'larında ham `#` hex kullanımı yok). `SomniaWindow` ve diyaloglarda `XmlLanguage("tr-TR")` + `SomniaFormatters` (`₺`, `27 Ara 2026`, `27.12.2026`) kullanılarak tek bir `$` veya `MM/dd/yyyy` kalmaz.
- **Güvenli Token & Kimlik Bilgisi Saklama:** Google OAuth tokenları ve `client_secret` verileri Windows DPAPI (`ProtectedData`, `DataProtectionScope.CurrentUser`) ile şifrelenerek `%LOCALAPPDATA%\Somnia\google-auth\` altında saklanır; hiçbir gizli veri loglanmaz veya repoya işlenmez.
- **Gerçek Modül Kataloğu:** 5 çekirdek modül (`notes`, `tasks`, `calendar`, `finance`, `water`) + 3 yeni tam işlevsel modül (`focus`, `habits`, `quicklinks`) SQLite üzerinden canlı olarak yüklenir/kaldırılır; sol menü ve Ana Sayfa kartları anlık güncellenir. Ölü "Çok yakında" modülleri kaldırılır.
- **FluentFlyout Koruması:** `MainWindow`, `TaskbarWindow`, `MediaFlyoutPage`, `TaskbarWidgetPage` ve `SystemPage` korunur; "Şu An Çalıyor" kartı `FluentFlyoutMediaBridge` üzerinden yalnızca mevcut medya oturumunu okur ve standart oynatma metodlarını tetikler.

## Görev Listesi

### Faz 1: Temel Altyapı, Paketler & Veritabanı
- [ ] Görev 1: Google API (`Google.Apis.Auth`, `Calendar.v3`, `Tasks.v1`, `Drive.v3`) ve `ProtectedData` paketlerini ekle, restore doğrulaması yap.
- [ ] Görev 2: Entity güncellemeleri (`GoogleEventId`, `GoogleTaskId`, `GoogleDriveFileId`, `UpdatedAt`, `IsDeleted`, `Description`/`Notes`) + yeni modül tabloları (`FocusSessions`, `Habits`, `HabitLogs`, `QuickLinks`) + EF Core migration oluştur ve `SomniaBackupService` şema doğrulamasını güncelle.
- [ ] Görev 3: `FocusService`, `HabitsService`, `QuickLinksService`, `PreferencesService`, `SomniaFormatters` ve `OrbitService` canlı durum/değişiklik bildirim altyapısını SOLID ilkelere uygun yaz + birim testlerini ekle.

### Kontrol Noktası 1
- [ ] `dotnet build` ve `dotnet test` sıfır hata ile geçer.

### Faz 2: Modül Kataloğu & Yeni Modül Ekranları
- [ ] Görev 4: `SomniaModuleCatalog` ve `ModuleCatalogViewModel` / `ModuleCatalogPage` tamiri — Yükle / Kaldır / Aç butonları, kategori filtreleri, sol menü canlı senkronizasyonu.
- [ ] Görev 5: `FocusPage` (Pomodoro), `HabitsPage` (Alışkanlık Takibi) ve `QuickLinksPage` (Hızlı Komutlar) ViewModel + WPF-UI View implementasyonları.

### Kontrol Noktası 2
- [ ] Modül Kataloğu ve yeni modül testleri geçer, derleme temiz.

### Faz 3: Jarvis Komuta Merkezi & Alt Sayfa UI/UX İyileştirmeleri
- [ ] Görev 6: `SomniaTheme.xaml`, `SomniaFormatConverters`, `FluentFlyoutMediaBridge` ve `QuickTaskDialog` oluştur.
- [ ] Görev 7: `SomniaWindow` ("Ana Sayfa" menüsü, dinamik modül görünürlüğü, `tr-TR` XmlLanguage) ve `OrbitPage` / `OrbitViewModel` (Jarvis Hero, saatlik kişisel selamlama, canlı özet cümlesi, Hızlı Aksiyonlar, Şu An Çalıyor mini kontrol kartı, eşit yükseklikte KPI kartları + ProgressRing, gerçek canlı durumlu aktif modül kartları).
- [ ] Görev 8: Alt sayfaları (`NotesPage`, `TasksPage`, `CalendarPage`, `FinancePage`, `WaterPage`, `NoteEditorDialog`) tutarlı WPF-UI tasarım dili, tam CRUD ve `₺` / `tr-TR` formatlarıyla iyileştir; 29 yerelleştirme sözlüğünü güncelle.

### Kontrol Noktası 3
- [ ] Tüm UI/yerelleştirme/ViewModel testleri geçer.

### Faz 4: Google Entegrasyonu (OAuth 2.0 + Çift Yönlü Senkronizasyon)
- [ ] Görev 9: `DpapiDataProtectionService`, `DpapiGoogleDataStore`, `GoogleCredentialStore` ve `GoogleAuthService` (Desktop OAuth 2.0 loopback + email okuma + revoke/disconnect).
- [ ] Görev 10: `RruleConverter`, `GoogleCalendarSyncService`, `GoogleTasksSyncService`, `GoogleDriveNotesSyncService` (Markdown + Frontmatter) ve `GoogleSyncCoordinator` (LWW çakışma çözümü + birim testleri).
- [ ] Görev 11: `LocalDataPage` / `GoogleIntegrationViewModel` ekranı (`client_secret.json` seçici, manuel Client ID/Secret girişi, Bağlan/Bağlantıyı Kes, hesap e-postası, son senkronizasyon zamanı, modül bazlı aç/kapa anahtarları, Şimdi Senkronize Et ve InfoBar geri bildirimi).

### Kontrol Noktası 4: Doğrulama & Teslim
- [ ] Tüm birim ve entegrasyon testleri (`dotnet test`) ve derleme (`dotnet build`) sıfır hata ile geçer.
- [ ] Uygulama canlı çalıştırılıp tüm ekranlar tek tek doğrulanır.
- [ ] `PROJECT_MEMORY.md` güncellenir, temiz commit + GitHub push yapılır.

## Riskler ve Önlemler
| Risk | Etki | Önlem |
|------|------|-------|
| Mevcut SQLite DB'si olan kullanıcıda migration hatası | Yüksek | EF Core migration + `SomniaDatabaseInitializer` otomatik güvenlik kopyası |
| `SomniaLocalizationTests` 29 sözlük eşleşmesi | Orta | Tüm yeni `Somnia*` anahtarları 29 sözlüğe eksiksiz işlenir |
| `OfflineRuntimeBoundaryTests` ağ kuralları | Orta | FluentFlyout çekirdek kısıtları korunur, yalnızca opt-in `Somnia\Sync\` katmanı muaf tutulur |
| WPF varsayılan `en-US` kültürü (`$` / `MM/dd/yyyy`) | Yüksek | `SomniaWindow` `XmlLanguage("tr-TR")` + explicit `tr-TR` format converter'ları |
