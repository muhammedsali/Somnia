# Changelog

All notable changes to **Somnia** are documented in this file.

## [2.0.0] — Windows 11 Local-First Command Center

### Added
- **Outlook-Style Calendar:** Full Monday-first monthly grid (`Day`, `Work Week`, `Week`, `Month`), reusable left mini calendar with clickable 12-month year picker (`Oca..Ara`), event-type filters, recurring events (`RRULE`), and slide-over event editor.
- **Outlook / Microsoft To Do-Style Tasks:** Smart lists (`Günüm`, `Önemli`, `Planlanan`, `Görevler`), persistent custom SQLite lists (`+ Yeni liste`), `Table | List` switcher, single-line `+ Görev ekle`, star importance toggle, and circular completion checkboxes moving checked items into a collapsible `Tamamlandı` group.
- **Prayer Times, 5-Vakit Namaz Tracker & Qaza Ledger:** 100% offline Diyanet astronomical engine for 81 Turkish provinces + global cities, Outlook To Do style 5-prayer checklist (`Vaktinde`, `Cemaatle`, `Kaza`, `Mazeretli`, `Sünnet`, `Vitir/Duha/Teheccüd/Evvabin`), Outlook monthly `S Ö İ A Y` prayer calendar, 28-day heatmap, per-prayer analytics, 6-slot Qaza ledger with bulk Year/Month/Day calculator, Home quick 5-prayer strip, taskbar countdown capsule, and Windows Toast alerts.
- **Redesigned Masonry Notes:** Custom `MasonryPanel`, frosted translucent color cards, inline interactive checklists, quick composer, folders, tags, instant Undo, and Google Keep JSON/ZIP import.
- **9 Native Modules + Live Module Catalog:** `Notes`, `Tasks`, `Calendar`, `Finance (₺)`, `Water`, `Prayer`, `Focus / Pomodoro`, `Habits`, and `Quick Links`.
- **3-Theme System & Visual Polish:** Live title-bar switching between **RGB Wave**, **Dark**, and **Light** themes, Acrylic Blur Opacity (`0–255`), unified single `SomniaWindow`, and aurora squircle Somnia branding.
- **Opt-In Two-Way Google Sync:** DPAPI-encrypted OAuth 2.0 loopback syncing Calendar v3, Tasks v1, and Drive v3 (`Somnia/Notlar/*.md`) via Last-Write-Wins.
- **Windows Per-User Installer:** One-click `Somnia-Kurulum.bat` / `installer/Install-Somnia.ps1` with Start Menu & Desktop shortcuts, Windows Apps & Features uninstaller, and silent `--background` system-tray startup.
- **Automated Test Suite:** 159 xUnit unit, SQLite migration, localization, and XAML icon validation tests.
