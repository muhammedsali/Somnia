<p align="center">
  <img src="docs/assets/somnia-banner.svg" alt="Somnia — Windows 11 Local-First Komuta Merkezi ve Verimlilik Çalışma Alanı" width="100%" />
</p>

<p align="center">
  <a href="https://github.com/muhammedsali/Somnia/releases/latest">
    <img src="https://img.shields.io/github/v/release/muhammedsali/Somnia?style=for-the-badge&logo=github&color=38BDF8&label=%C4%B0ndir" alt="Son Sürüm" />
  </a>
  <a href="https://github.com/muhammedsali/Somnia/releases">
    <img src="https://img.shields.io/github/downloads/muhammedsali/Somnia/total?style=for-the-badge&color=2DD4BF&label=%C4%B0ndirmeler" alt="Toplam İndirme" />
  </a>
  <a href="https://github.com/muhammedsali/Somnia/actions/workflows/ci.yml">
    <img src="https://img.shields.io/github/actions/workflow/status/muhammedsali/Somnia/ci.yml?branch=main&style=for-the-badge&logo=githubactions&logoColor=white&label=CI%20Derleme%20%26%20Test" alt="CI Derleme ve Test" />
  </a>
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 10" />
  <img src="https://img.shields.io/badge/Windows-11-0078D4?style=for-the-badge&logo=windows11&logoColor=white" alt="Windows 11" />
  <img src="https://img.shields.io/badge/Testler-159%20Ba%C5%9Far%C4%B1l%C4%B1-10B981?style=for-the-badge&logo=xunit&logoColor=white" alt="159 Başarılı Test" />
  <a href="LICENSE">
    <img src="https://img.shields.io/badge/Lisans-GPL--3.0-blue?style=for-the-badge" alt="Lisans GPL-3.0" />
  </a>
</p>

<p align="center">
  <a href="README.md">🇬🇧 English</a> &nbsp;|&nbsp; <strong>🇹🇷 Türkçe</strong>
</p>

<p align="center">
  <a href="#-neden-somnia">Neden Somnia</a> •
  <a href="#-9-yerli-modül">9 Modül</a> •
  <a href="#-öne-çıkan-deneyimler">Öne Çıkanlar</a> •
  <a href="#-3-tema-sistemi-ve-görev-çubuğu">Tema &amp; Görev Çubuğu</a> •
  <a href="#-windows-kurulumu">Kurulum</a> •
  <a href="#-mimari">Mimari</a> •
  <a href="#-isteğe-bağlı-google-senkronizasyonu">Google Eşitleme</a> •
  <a href="#-katkıda-bulunma">Katkı</a>
</p>

---

## ✨ Neden Somnia?

Günlük planlama, notlar, görevler, ibadet takibi ve medya kontrolü için onlarca farklı sekme ve ücretli abonelik arasında dağılmak yerine **Somnia**, hepsini tek bir hızlı, şık ve **tamamen yerel (Local-First)** Windows 11 masaüstü komuta merkezinde birleştirir.

- **%100 Ücretsiz ve Açık Kaynak** — Premium kilidi yok, reklam yok, abonelik yok, telemetri yok.
- **Önce Yerel (Local-First) Gizlilik** — Tüm notların, görevlerin, takvimin, bütçen, namaz ve kaza kayıtların kendi bilgisayarında `%LOCALAPPDATA%\Somnia\somnia.db` SQLite veritabanında saklanır.
- **Canlı Masaüstü Entegrasyonu** — Windows 11 medya açılır penceresi, ses çıkış cihazı değiştirici ve sol alt görev çubuğunda **canlı ezan vakti geri sayımı + Şu An Çalıyor** kapsülü.
- **İsteğe Bağlı Bulut Eşitleme** — Dilersen kendi Google hesabını Windows DPAPI ile şifreli OAuth 2.0 üzerinden bağlayıp Google Calendar, Tasks ve Drive ile çift yönlü eşitleyebilirsin.

---

## 🧩 9 Yerli Modül

<p align="center">
  <img src="docs/assets/somnia-modules-overview.svg" alt="Somnia 9 Yerli Modül Ekosistemi" width="100%" />
</p>

Uygulama içindeki **Modül Kataloğu** üzerinden istediğin modülü tek tıkla açıp kapatabilirsin; sol menü ve Ana Sayfa anlık olarak güncellenir:

| Modül | Ne İşe Yarar? | Öne Çıkan Özellikler |
| :--- | :--- | :--- |
| **🏠 Komuta Merkezi (Ana Sayfa)** | Günlük kişisel özet panon | Saate göre karşılama, canlı günlük özet, hızlı aksiyonlar, 5 vakit namaz hızlı işaretleme şeridi, Şu An Çalıyor mini kontrolü |
| **🌙 Ezan Vakitleri & Namaz Takibi** | Günlük ibadet ve geri sayım merkezi | 81 il + uluslararası şehir çevrimdışı Diyanet hesaplama, Outlook To Do tarzı 5 vakit işaretleme, aylık `S Ö İ A Y` takvimi, 28 günlük ısı haritası, 6 vakitlik Kaza Defteri |
| **📅 Takvim** | Outlook tarzı görsel planlayıcı | Tam Aylık / Haftalık / Çalışma Haftası / Günlük görünüm, sol mini takvim + 12 aylık yıl seçici, tür filtreleri, `RRULE` tekrarlama |
| **✅ Görevler (To Do)** | Outlook / Microsoft To Do deneyimi | Akıllı listeler (`Günüm`, `Önemli`, `Planlanan`, `Görevler`), özel SQLite listeleri, Tablo/Liste görünümü, dairesel tik → açılır `Tamamlandı` grubu |
| **📝 Notlar** | Cam tonlu Masonry not ve listeler | Özel `MasonryPanel`, sayfa içi hızlı oluşturucu, renkli kartlar, satır içi kontrol listeleri, klasör/etiket, anlık Geri Al, Google Keep içe aktarma |
| **💳 Finans (₺)** | Kişisel gelir, gider ve bütçe | Aylık gelir/gider/bakiye özeti, kategori bazlı harcama limitleri ve Türkçe `₺` biçimlendirmesi |
| **💧 Su Takibi** | Günlük hidrasyon takibi | Dairesel ilerleme halkası, tek tık `+200 / +250 / +500 ml`, özelleştirilebilir günlük hedef ve ardışık seri |
| **⏱️ Odak / Pomodoro** | Derin çalışma zamanlayıcısı | Odak ve mola seansları, günlük/haftalık toplam odak süresi kaydı |
| **✨ Alışkanlık Takibi** | Günlük rutin ve seri takibi | Tek tık işaretleme, son 7 günlük ritim şeridi, kategoriler ve seri rekoru |
| **⚡ Hızlı Komutlar** | Masaüstü kısayol başlatıcı | Sık kullanılan klasör, uygulama ve web adreslerini tek tıkla başlat |

---

## 🌟 Öne Çıkan Deneyimler

### 🌙 Çevrimdışı Ezan Vakitleri, 5 Vakit Namaz Takibi ve Kaza Defteri
- **%100 Çevrimdışı Diyanet Motoru:** Türkiye'nin **81 ili ve dünya şehirleri** için Diyanet astronomik açılarıyla vakit hesaplama, Hicri tarih, vakit başına ±30 dk temkin kalibrasyonu ve Windows bildirimleri.
- **Tek Tıkla 5 Vakit Takibi (Outlook To Do Akışı):** **Sabah, Öğle (Cuma günleri `Cuma` rozetli), İkindi, Akşam ve Yatsı** vakitlerindeki boş daireye (`○`) dokunduğunda vakit anında alttaki açılır **`⌄ Kılındı`** bölümüne geçer.
- **Zengin İbadet Seçenekleri:** Her vakit için **Vaktinde**, **Cemaatle**, **Kaza**, **Mazeretli** (seriyi kırmadan korur) ve **Sünnet** yıldızı; ayrıca opsiyonel **Vitir (Vacip), Kuşluk (Duha), Teheccüd ve Evvabin** çipleri.
- **Outlook Aylık Namaz Takvimi:** Ayın tüm günlerini tek bakışta renkli **`S Ö İ A Y`** mini rozetleriyle gör; sol mini takvimdeki 12 aylık yıl seçiciyle istediğin geçmiş güne zıpla.
- **İstatistikler ve Kaza Namazı Defteri:** Mevcut ve en iyi seri, 30 günlük devamlılık ve cemaat oranı, 28 günlük ısı haritası, vakit bazlı güçlü/gelişime açık analiz ve **Sabah..Vitir** 6 vakitlik Kaza Defteri + Yıl/Ay/Gün toplu kaza hesaplayıcı.

### 📅 Outlook Tarzı Takvim & ✅ Microsoft To Do Tarzı Görevler
- **Takvim:** Pazartesi başlangıçlı tam **Aylık Izgara**, `Gün / Çalışma haftası / Hafta / Ay` geçişleri, tıklandığında `Oca..Ara` 12 aylık seçiciye dönüşen **Sol Mini Takvim**, kategori filtreleri ve yalnızca gerektiğinde sağdan açılan etkinlik düzenleyici.
- **Görevler:** Sol kenar çubuğunda `Günüm`, `Önemli`, `Planlanan`, `Görevler` ve kalıcı **`+ Yeni liste`** özel listeleri; **Tablo | Liste** geçişi, Enter ile anında ekleyen tek satır **`+ Görev ekle`** çubuğu, yıldız önem işareti ve tıklanınca açılır **`⌄ Tamamlandı`** grubuna inen dairesel tikler.

### 📝 Yenilenen Masonry Notlar & Google Keep İçe Aktarma
- Özel **`MasonryPanel`** yerleşimi, cam tonlu renkli kartlar, kart içinde tıklanabilir kontrol listeleri, tek tıkla kopyalama/çoğaltma/renk değiştirme, silme sonrası anlık **Geri Al** ve **Google Keep Takeout (`.zip` / `.json`)** aktarım desteği.

---

## 🎨 3 Tema Sistemi ve Görev Çubuğu

| Özellik | Detay |
| :--- | :--- |
| **3 Tam Pencere Teması** | Başlık çubuğundan tek tıkla **RGB Dalga** (hareketli aurora arka plan), **Siyah** ve **Beyaz** temaları arasında yüksek kontrastlı geçiş. |
| **Akrilik Bulanıklık Opaklığı** | Windows DWM akrilik cam efektini `0–255` aralığında dilediğin gibi ayarla. |
| **Windows 11 Görev Çubuğu Aracı** | Sol alt görev çubuğunda **solda canlı ezan vakti geri sayımı, sağda Şu An Çalıyor medya kapsülü** (medya kapalıyken sade ezan sayacı). Ezan alanına tıklayınca doğrudan Namaz Takibi sayfası açılır. |
| **Ses Çıkış Cihazı Seçici** | Medya penceresi veya sistem tepsisinden kulaklık/hoparlör arasında hızla geçiş yap. |

---

## 🚀 Windows Kurulumu

### Yöntem 1 — GitHub Releases'tan Hazır İndir (Önerilen — .NET SDK Gerektirmez)

> **⬇️ [Somnia Son Sürümü İndir (Windows 10/11 64-bit)](https://github.com/muhammedsali/Somnia/releases/latest)**

İhtiyacına göre iki hazır paketten birini seç:
- **`Somnia-v2.0.0-win-x64-Setup.zip`** *(Önerilen)* — ZIP'i aç ve **`Somnia-Kurulum.bat`** dosyasına çift tıkla; `%LOCALAPPDATA%\Programs\Somnia` dizinine kurar, **Başlat Menüsü + Masaüstü kısayolu**, Windows **Yüklü Uygulamalar kaldırıcısı** ve sessiz sistem tepsisi otomatik başlangıcını (`--background`) otomatik ayarlar.
- **`Somnia-v2.0.0-win-x64.exe`** *(Taşınabilir / Portable)* — Kurulum gerektirmeyen tek dosya çalışma sürümü; indir ve doğrudan çift tıklayarak çalıştır.

### Yöntem 2 — Kaynak Koddan Kurulum veya Derleme

**Gereksinimler:** Windows 10/11 (`x64`) ve [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
# Depoyu klonla
git clone https://github.com/muhammedsali/Somnia.git
cd Somnia

# Tek tıkla Release derle ve kur
powershell -ExecutionPolicy Bypass -File .\installer\Install-Somnia.ps1

# Veya doğrudan derle ve 159 testi çalıştır
dotnet build .\SomniaWPF\Somnia.csproj
dotnet test .\Somnia.Tests\Somnia.Tests.csproj
dotnet run --project .\SomniaWPF\Somnia.csproj
```

---

## 🏗️ Mimari

Somnia; sözleşmeler, veritabanı varlıkları, saf hesaplayıcılar, servisler, ViewModel'ler ve WPF görünümleri arasında kesin ayrım sağlayan **SOLID** mimariyle geliştirilmiştir:

```mermaid
flowchart LR
    subgraph UI["Frontend — WPF-UI / MVVM"]
        Shell["SomniaWindow<br/>3 Tema + Dinamik Menü"]
        Pages["9 Yerli Sayfa<br/>(Takvim, Görevler, Namaz, Notlar...)"]
        Controls["Paylaşılan Kontroller<br/>(OutlookMiniCalendar, MasonryPanel, RgbWave)"]
        Taskbar["Görev Çubuğu Aracı &<br/>Medya Penceresi"]
    end

    subgraph VM["Sunum Katmanı"]
        ViewModels["CommunityToolkit.Mvvm<br/>ViewModel'leri"]
    end

    subgraph Core["Backend — SOLID Domain & Servisler"]
        Calc["Saf Hesaplayıcılar<br/>(DiyanetVakit, NamazAnalitik,<br/>TakvimIzgara, RgbDalga)"]
        Services["Kalıcılık Servisleri<br/>(Notlar, Görevler, Takvim, Finans,<br/>Su, NamazTakip, Odak, Alışkanlık, Kısayollar)"]
        Sync["İsteğe Bağlı Google Sync<br/>(DPAPI OAuth + Last-Write-Wins)"]
    end

    subgraph Data["Yerel Depolama & OS"]
        SQLite[("SQLite + EF Core 10<br/>%LOCALAPPDATA%/Somnia/somnia.db")]
        WinAPI["Windows 11 SMTC,<br/>NAudio, Bildirim & DWM"]
    end

    Shell --> Pages --> ViewModels
    Controls --> Pages
    Taskbar --> WinAPI
    Taskbar --> Calc
    ViewModels --> Services
    ViewModels --> Calc
    Services --> SQLite
    Sync --> SQLite
```

---

## ☁️ İsteğe Bağlı Google Senkronizasyonu

Somnia kurulduğu anda **internet olmadan %100 çevrimdışı** çalışır. Dilersen **Yerel Veri ve Google Entegrasyonu** ekranından kendi Google Cloud Masaüstü OAuth 2.0 bilgilerini ekleyebilirsin (diskte **Windows DPAPI `CurrentUser`** ile şifrelenir):
- **Takvim** ↔ Google Calendar v3 (`RRULE` tekrarlama desteğiyle)
- **Görevler** ↔ Google Tasks v1 (`@default`)
- **Notlar** ↔ Google Drive v3 (`Somnia/Notlar/*.md` YAML + kontrol listeleri)

Ayrıntılar için [Gizlilik Politikası](PRIVACY-POLICY.md) ve [Güvenlik Politikası](SECURITY.md) belgelerine göz atabilirsin.

---

## 🤝 Katkıda Bulunma

Hata bildirimleri, yeni özellik fikirleri ve Pull Request'ler her zaman memnuniyetle karşılanır!
- [Katkı Rehberi](.github/CONTRIBUTING.md) ve [Davranış Kuralları](CODE_OF_CONDUCT.md) belgelerini inceleyin.
- Öneri ve hataları [GitHub Issues](https://github.com/muhammedsali/Somnia/issues) üzerinden paylaşın.

---

## 📄 Lisans

- **[GNU General Public License v3.0](LICENSE)** (`GPL-3.0-or-later`) ile lisanslanmıştır.

<p align="center">
  Windows 11 için özenle geliştirildi • Somnia işine yaradıysa GitHub'da ⭐ vermeyi unutma!
</p>
