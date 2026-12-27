# Somnia

**Somnia** is a local-first personal **Command Center**, productivity workspace, and Windows 11 desktop media companion built with .NET 10, WPF-UI (Fluent Design / Mica), and SQLite.

## Key Features
- **Personal Command Center (Home):** Dynamic time-of-day greeting, live daily briefing computed from local SQLite records, quick actions (`+ Quick Note`, `+ Add Task`, `+250 ml Water`, `Google Sync`), and a live **Now Playing** mini media control card.
- **Live Module Catalog (8 Native Modules):** `Notes`, `Tasks`, `Calendar`, `Finance`, `Water`, `Focus / Pomodoro`, `Habits`, and `Quick Links`. Enable or disable modules persistently in SQLite with real-time navigation and dashboard updates.
- **Local-First + Opt-in Two-Way Google Sync:** Works completely offline via `%LOCALAPPDATA%\Somnia\somnia.db`. When connected through OAuth 2.0 Desktop Loopback (tokens encrypted via Windows DPAPI), supports Last-Write-Wins two-way sync for Google Calendar v3 (`RRULE`), Google Tasks v1, and Google Drive v3 (`Somnia/Notlar` Markdown files).
- **Desktop Media Flyout & Taskbar Widget:** Native Windows 11 media flyout, output device switcher, taskbar media widget, and system tray companion.

## Windows Installation
Double-click **`Somnia-Kurulum.bat`** or run:

```powershell
powershell -ExecutionPolicy Bypass -File .\installer\Install-Somnia.ps1
```

This builds the self-contained Release package into `%LOCALAPPDATA%\Programs\Somnia`, creates Start Menu and Desktop shortcuts, registers a clean Windows Apps & Features uninstaller, and configures silent system-tray auto-start (`--background`).

## Build & Test
```powershell
dotnet build .\SomniaWPF\Somnia.csproj
dotnet test .\Somnia.Tests\Somnia.Tests.csproj
```
