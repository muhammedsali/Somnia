# Somnia

**Somnia**, Windows 11 için .NET 10, WPF-UI (Fluent Design / Mica) ve SQLite ile geliştirilmiş kişisel **Komuta Merkezi**, verimlilik çalışma alanı ve masaüstü medya kontrol uygulamasıdır.

## Öne Çıkan Özellikler
- **Kişisel Komuta Merkezi (Ana Sayfa):** Saat dilimine göre kişisel karşılama, SQLite verilerinden canlı günlük özet, hızlı aksiyonlar (`+ Hızlı Not`, `+ Görev Ekle`, `+250 ml Su`, `Google Senkronize Et`) ve **Şu An Çalıyor** mini medya kontrol kartı.
- **8 Yerli Modüllü Canlı Modül Kataloğu:** `Notlar`, `Görevler`, `Takvim`, `Finans (₺)`, `Su Takibi`, `Odak / Pomodoro`, `Alışkanlık Takibi` ve `Hızlı Komutlar`. Her modül tek tıkla etkinleştirilir veya gizlenir; sol menü ve Ana Sayfa anlık güncellenir.
- **Local-First + Çift Yönlü Google Entegrasyonu:** İnternet olmadan SQLite üzerinden hızla çalışır; Google hesabınızı DPAPI ile şifreli OAuth 2.0 üzerinden bağladığınızda Takvim (Google Calendar v3 + `RRULE`), Görevler (Google Tasks v1) ve Notlar (Google Drive `Somnia/Notlar` Markdown) çift yönlü (Last-Write-Wins) eşitlenir.
- **Medya Penceresi & Görev Çubuğu Widget'ı:** Windows 11 ile uyumlu medya açılır penceresi, ses çıkış cihazı seçici, görev çubuğu medya bileşeni ve sistem tepsisi entegrasyonu.

## Windows Kurulumu
Proje kök dizinindeki **`Somnia-Kurulum.bat`** dosyasına çift tıklayın veya PowerShell'de çalıştırın:

```powershell
powershell -ExecutionPolicy Bypass -File .\installer\Install-Somnia.ps1
```

Kurulum:
- Uygulamayı `%LOCALAPPDATA%\Programs\Somnia` dizinine kendi kendine yeten Release tek dosya olarak kurar,
- Başlat Menüsü ve Masaüstü kısayollarını oluşturur,
- Windows **Ayarlar > Yüklü Uygulamalar** listesine kaldırıcıyla birlikte kaydeder,
- Bilgisayar açılışında arka planda sistem tepsisinde sessizce başlamasını yapılandırır (`--background`).

## Geliştirme ve Test Komutları
```powershell
dotnet build .\SomniaWPF\Somnia.csproj
dotnet test .\Somnia.Tests\Somnia.Tests.csproj
```
