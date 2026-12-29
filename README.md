<p align="center">
  <img src="docs/assets/somnia-banner.svg" alt="Somnia — Windows 11 Local-First Command Center & Productivity Workspace" width="100%" />
</p>

<p align="center">
  <a href="https://github.com/muhammedsali/Somnia/releases/latest">
    <img src="https://img.shields.io/github/v/release/muhammedsali/Somnia?style=for-the-badge&logo=github&color=38BDF8&label=Download" alt="Latest Release" />
  </a>
  <a href="https://github.com/muhammedsali/Somnia/releases">
    <img src="https://img.shields.io/github/downloads/muhammedsali/Somnia/total?style=for-the-badge&color=2DD4BF&label=Downloads" alt="Total Downloads" />
  </a>
  <a href="https://github.com/muhammedsali/Somnia/actions/workflows/ci.yml">
    <img src="https://img.shields.io/github/actions/workflow/status/muhammedsali/Somnia/ci.yml?branch=main&style=for-the-badge&logo=githubactions&logoColor=white&label=CI%20Build%20%26%20Tests" alt="CI Build & Tests" />
  </a>
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 10" />
  <img src="https://img.shields.io/badge/Windows-11-0078D4?style=for-the-badge&logo=windows11&logoColor=white" alt="Windows 11" />
  <img src="https://img.shields.io/badge/Tests-159%20Passing-10B981?style=for-the-badge&logo=xunit&logoColor=white" alt="159 Tests Passing" />
  <a href="LICENSE">
    <img src="https://img.shields.io/badge/License-GPL--3.0-blue?style=for-the-badge" alt="License GPL-3.0" />
  </a>
</p>

<p align="center">
  <strong>🇬🇧 English</strong> &nbsp;|&nbsp; <a href="README.tr.md">🇹🇷 Türkçe</a>
</p>

<p align="center">
  <a href="#-why-somnia">Why Somnia</a> •
  <a href="#-9-native-modules">Modules</a> •
  <a href="#-signature-experiences">Highlights</a> •
  <a href="#-3-theme-system--taskbar-widget">Themes &amp; Taskbar</a> •
  <a href="#-installation">Installation</a> •
  <a href="#-architecture">Architecture</a> •
  <a href="#-optional-google-two-way-sync">Google Sync</a> •
  <a href="#-contributing">Contributing</a>
</p>

---

## ✨ Why Somnia?

Modern productivity is fragmented across bloated browser tabs, subscription-locked apps, and cloud trackers. **Somnia** unifies your daily workflow into a single, blazing-fast, **local-first Windows 11 desktop Command Center** built natively on **.NET 10**, **WPF-UI (Fluent Design)**, and **SQLite**.

- **100% Free & Open Source** — Zero paywalls, zero subscriptions, zero ads, zero telemetry.
- **Local-First by Design** — Every note, task, calendar event, budget, habit, prayer log, and Qaza record stays securely on your device (`%LOCALAPPDATA%\Somnia\somnia.db`).
- **Live Desktop Integration** — Native Windows 11 media flyout, output device switcher, and a persistent taskbar capsule showing **live prayer countdown + Now Playing media**.
- **Opt-In Cloud Sync** — Prefer cloud backup? Optionally connect your own Google account via DPAPI-encrypted OAuth 2.0 loopback for two-way sync across Google Calendar, Tasks, and Drive.

---

## 🧩 9 Native Modules

<p align="center">
  <img src="docs/assets/somnia-modules-overview.svg" alt="Somnia 9 Native Modules Ecosystem" width="100%" />
</p>

Every module can be enabled or hidden dynamically from the built-in **Module Catalog** with instant sidebar and Home dashboard synchronization:

| Module | What It Does | Key Highlights |
| :--- | :--- | :--- |
| **🏠 Command Center (Home)** | Your personal daily hub | Time-of-day greeting, live daily briefing, quick actions, 5-prayer quick strip, Now Playing mini controls |
| **🌙 Prayer Times & Namaz Tracker** | Complete daily worship & countdown hub | 100% offline Diyanet engine (81 TR provinces + global cities), Outlook To Do 5-vakit check, monthly grid, 28-day heatmap, 6-slot Qaza ledger |
| **📅 Calendar** | Outlook-style visual scheduler | Full Month / Week / Work Week / Day views, left mini calendar + 12-month year picker, event-type filters, `RRULE` recurrence |
| **✅ Tasks (To Do)** | Outlook / Microsoft To Do workspace | Smart lists (`My Day`, `Important`, `Planned`, `Tasks`), custom SQLite lists, Table/List view, circular check → collapsible `Completed` group |
| **📝 Notes** | Frosted Masonry notes & checklists | Custom `MasonryPanel`, inline quick composer, color-tinted cards, folders, tags, instant Undo, Google Keep JSON/ZIP import |
| **💳 Finance** | Local income, expense & budget tracker | Monthly cash-flow overview, per-category spending limits, Turkish Lira (`₺`) precision formatting |
| **💧 Water Tracker** | Daily hydration monitor | Circular progress ring, one-tap `+200 / +250 / +500 ml` presets, custom targets, streak tracking |
| **⏱️ Focus / Pomodoro** | Deep-work session timer | Focus & break intervals with daily and weekly focus time history |
| **✨ Habits** | Daily routine builder | One-click check-ins, 7-day visual rhythm strip, category tags, consecutive streaks |
| **⚡ Quick Links** | Desktop command launcher | Launch favorite folders, apps, and URLs in a single click |

---

## 🌟 Signature Experiences

### 🌙 Offline Prayer Times, 5-Vakit Tracking & Qaza Ledger
Built with deep domain care for accuracy and calm habit building (no guilt-tripping UX):
- **100% Offline Diyanet Engine:** Astronomical prayer times for all **81 Turkish provinces + major international cities**, Hijri calendar, ±30-minute per-prayer *temkin* calibration, and configurable Windows Toast reminders.
- **Outlook To Do-Style 5-Vakit Checklist:** Tap the circular check (`○`) on **Sabah, Öğle (with Friday *Cuma* badge), İkindi, Akşam, or Yatsı** and watch it glide cleanly into the collapsible **`⌄ Kılındı`** section.
- **Detailed Statuses & Extra Worship:** Refine any slot in one tap as **On Time (*Vaktinde*)**, **Congregation (*Cemaatle*)**, **Qaza (*Kaza*)**, or **Excused (*Mazeretli* — streak-preserving grace)**, toggle **Sunnah**, plus optional **Witr, Duha, Tahajjud, and Awwabin** chips.
- **Outlook Monthly Prayer Calendar:** Inspect an entire month at a glance with color-coded **`S Ö İ A Y`** pills inside every calendar cell and jump to any past day via the mini calendar's 12-month picker.
- **Analytics & 6-Slot Qaza Ledger:** Active & best streaks, 30-day consistency & congregation rates, 28-day heatmap, per-prayer strength insights, and a 6-category Qaza tracker (**Sabah → Witr**) with a Year/Month/Day bulk calculator.

### 📅 Outlook-Style Calendar & ✅ Microsoft To Do-Style Tasks
- **Calendar:** Opens directly to a crisp Monday-first **Monthly Grid** with `Day`, `Work Week`, `Week`, and `Month` modes, a reusable **Left Mini Calendar** that flips into a **12-Month Year Picker (`Jan..Dec`)**, event-type filters, and a slide-over event editor with daily/weekly recurrence.
- **Tasks:** Left sidebar with smart lists (`Günüm`, `Önemli`, `Planlanan`, `Görevler`) + persistent custom SQLite lists (`+ Yeni liste`), **Table | List** layout toggle, instant single-line **`+ Görev ekle`** bar (Enter to create), star importance toggle, and circular completion checkboxes that cleanly move finished items into a collapsible **`⌄ Tamamlandı`** group.

### 📝 Redesigned Masonry Notes & Google Keep Import
- Custom WPF **`MasonryPanel`** with frosted translucent color cards, interactive inline checklists, quick in-page note/list composer, folder & tag filtering, single-click duplicate/copy/color picker, instant **Undo** after delete, and **Google Keep Takeout (`.zip` / `.json`)** import.

---

## 🎨 3-Theme System & Taskbar Widget

| Feature | Details |
| :--- | :--- |
| **3 Full-Window Themes** | Switch live from the title bar between **RGB Wave** (animated aurora wave canvas), **Dark**, and **Light** with instant high-contrast text adaptation. |
| **Acrylic Blur Opacity** | Fine-tune DWM translucent blur intensity (`0–255`) for the media flyout and desktop surfaces. |
| **Windows 11 Taskbar Widget** | Anchors cleanly to the bottom-left taskbar: **Live Prayer Countdown on the left**, **Now Playing Media Capsule on the right** (collapses neatly to prayer-only when no media is active). Clicking the prayer badge opens Somnia directly on Prayer Times. |
| **Audio Device Switcher** | Quickly switch Windows audio output devices and manage per-session media playback directly from the flyout or system tray. |

---

## 🚀 Installation

### Option 1 — Direct Download from GitHub Releases (Recommended — No .NET SDK Required)

> **⬇️ [Download Somnia Latest Release (Windows 10/11 x64)](https://github.com/muhammedsali/Somnia/releases/latest)**

Choose whichever fits you best:
- **`Somnia-v2.0.0-win-x64-Setup.zip`** *(Recommended)* — Extract and double-click **`Somnia-Kurulum.bat`** to install Somnia to `%LOCALAPPDATA%\Programs\Somnia` with **Start Menu & Desktop shortcuts**, a standard **Windows Apps & Features uninstaller**, and silent system-tray startup (`--background`).
- **`Somnia-v2.0.0-win-x64.exe`** *(Portable)* — Single-file self-contained executable. Double-click to run immediately with zero installation.

### Option 2 — Install or Build from Source

**Prerequisites:** Windows 10/11 (`x64`) and [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
# Clone the repository
git clone https://github.com/muhammedsali/Somnia.git
cd Somnia

# One-click Release build & install
powershell -ExecutionPolicy Bypass -File .\installer\Install-Somnia.ps1

# Or build & run tests directly
dotnet build .\SomniaWPF\Somnia.csproj
dotnet test .\Somnia.Tests\Somnia.Tests.csproj
dotnet run --project .\SomniaWPF\Somnia.csproj
```

---

## 🏗️ Architecture

Somnia is engineered strictly around **SOLID principles** with clean separation between domain contracts, persistence, pure calculators, ViewModels, and Fluent WPF views:

```mermaid
flowchart LR
    subgraph UI["Frontend — WPF-UI / MVVM"]
        Shell["SomniaWindow<br/>3 Themes + Dynamic Nav"]
        Pages["9 Native Pages<br/>(Outlook Calendar, To Do, Prayer, Notes...)"]
        Controls["Reusable Controls<br/>(OutlookMiniCalendar, MasonryPanel, RgbWave)"]
        Taskbar["Taskbar Widget &<br/>Media Flyout"]
    end

    subgraph VM["Presentation Layer"]
        ViewModels["CommunityToolkit.Mvvm<br/>ViewModels"]
    end

    subgraph Core["Backend — SOLID Domain & Services"]
        Calc["Pure Calculators<br/>(DiyanetPrayerTimes, PrayerAnalytics,<br/>CalendarGrid, RgbWavePalette)"]
        Services["Persistence Services<br/>(Notes, Tasks, Calendar, Finance,<br/>Water, PrayerTracking, Focus, Habits, QuickLinks)"]
        Sync["Opt-In Google Sync<br/>(DPAPI OAuth + Last-Write-Wins Gateways)"]
    end

    subgraph Data["Local Storage & OS"]
        SQLite[("SQLite + EF Core 10<br/>%LOCALAPPDATA%/Somnia/somnia.db")]
        WinAPI["Windows 11 SMTC,<br/>NAudio, Toast & DWM"]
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

<details>
<summary><strong>📁 Project Structure & Tech Stack</strong></summary>

```text
Somnia/
├── SomniaWPF/                    # Main Windows 11 WPF application (.NET 10)
│   ├── Somnia/
│   │   ├── Contracts/            # Immutable DTOs, enums & domain metadata
│   │   ├── Data/                 # SomniaDbContext, Entities & EF Core Migrations
│   │   ├── Services/             # SOLID services, interfaces & pure calculators
│   │   ├── Sync/                 # Opt-in DPAPI OAuth & Google API gateways
│   │   ├── Theming/              # 3-theme palette engine (RGB Wave / Dark / Light)
│   │   ├── ViewModels/           # CommunityToolkit.Mvvm ViewModels
│   │   ├── Views/                # Fluent WPF Pages, Dialogs, Controls & Converters
│   │   └── Resources/            # SomniaTheme.xaml semantic brush tokens
│   ├── Controls/                 # TaskbarWidgetControl (prayer + media capsule)
│   ├── Classes/                  # Audio device monitor, blur helper, tray & notifications
│   └── Resources/                # Logo assets & 29 localization dictionaries
├── Somnia.Tests/                 # 159 xUnit unit, SQLite migration & XAML validation tests
├── Somnia.SourceGenerators/      # Roslyn source generators
├── installer/                    # Windows per-user installer & uninstaller scripts
└── docs/                         # Specs, architecture notes & SVG branding assets
```

| Layer | Technology |
| :--- | :--- |
| **Runtime & Language** | .NET 10 (`net10.0-windows10.0.22000.0`), C# |
| **UI Framework** | WPF + `unchihugo.WPF-UI` (4.4.3) + `MicaWPF` (6.3.2) + `CommunityToolkit.Mvvm` (8.4.2) |
| **Database** | Entity Framework Core 10 + SQLite (auto-backup before migrations) |
| **Media & Audio** | `Dubya.WindowsMediaController` + `NAudio` |
| **Cloud Sync (Optional)** | `Google.Apis.Auth`, Calendar v3, Tasks v1, Drive v3 + `ProtectedData` (Windows DPAPI) |
| **Testing** | xUnit (159 automated tests covering logic, SQLite migrations, localization & XAML icons) |

</details>

---

## ☁️ Optional Google Two-Way Sync

Somnia works **100% offline out of the box**. If you want cross-device synchronization:
1. Open **Yerel Veri ve Google Entegrasyonu** inside Somnia.
2. Provide your own Google Cloud Desktop OAuth 2.0 credentials (encrypted at rest using **Windows DPAPI `CurrentUser`** under `%LOCALAPPDATA%\Somnia\google-auth\`).
3. Click **Google ile Bağlan** to enable opt-in **Last-Write-Wins** two-way sync:
   - **Calendar** ↔ Google Calendar v3 (including `RRULE` recurrence)
   - **Tasks** ↔ Google Tasks v1 (`@default`)
   - **Notes** ↔ Google Drive v3 (`Somnia/Notlar/*.md` with YAML frontmatter + checklists)

Read the full [Privacy Policy](PRIVACY-POLICY.md) and [Security Policy](SECURITY.md) for details.

---

## 🤝 Contributing

Contributions, bug reports, feature suggestions, and translations are very welcome!
- Read our [Contributing Guide](.github/CONTRIBUTING.md) and [Code of Conduct](CODE_OF_CONDUCT.md).
- Report bugs or propose features via [GitHub Issues](https://github.com/muhammedsali/Somnia/issues).
- Every PR is automatically verified on Windows via GitHub Actions (`dotnet build` + all 159 `dotnet test` checks).

---

## 📄 License & Acknowledgments

- Released under the **[GNU General Public License v3.0](LICENSE)** (`GPL-3.0-or-later`).
- Somnia builds upon open-source Windows Fluent media/taskbar foundations and extends them into a full local-first productivity Command Center, prayer tracker, and Outlook-style workspace.

<p align="center">
  Made with care for Windows 11 • If Somnia helps your daily flow, consider giving it a ⭐ on GitHub!
</p>
