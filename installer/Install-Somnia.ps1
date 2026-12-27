# Somnia Windows Kurulum Betiği (Kullanıcı Kapsamlı Standart Kurulum)
# Somnia Windows Installer Script (Standard Per-User Desktop Installation)

param(
    [switch]$SkipBuild,
    [switch]$NoDesktopShortcut,
    [switch]$DisableAutoStart,
    [switch]$NoLaunch
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repoRoot "FluentFlyoutWPF\FluentFlyout.csproj"
$publishDir = Join-Path $repoRoot "FluentFlyoutWPF\bin\Release\net10.0-windows10.0.22000.0\win-x64\publish"
$installDir = Join-Path $env:LOCALAPPDATA "Programs\Somnia"
$installedExe = Join-Path $installDir "Somnia.exe"
$iconSource = Join-Path $repoRoot "FluentFlyoutWPF\Resources\SomniaLogo.ico"
$installedIcon = Join-Path $installDir "SomniaLogo.ico"
$uninstallScriptSource = Join-Path $PSScriptRoot "Uninstall-Somnia.ps1"
$installedUninstallScript = Join-Path $installDir "Uninstall-Somnia.ps1"
$startMenuShortcut = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\Somnia.lnk"
$desktopShortcut = Join-Path ([Environment]::GetFolderPath("Desktop")) "Somnia.lnk"

Write-Host ""
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "  Somnia Windows Kurulumu Başlatılıyor..." -ForegroundColor Cyan
Write-Host "==================================================" -ForegroundColor Cyan

# 1. Release tek dosya sürümünü derle / yayınla. // Build and publish Release single-file package.
if (-not $SkipBuild) {
    Write-Host "[1/5] Somnia Release (win-x64) paketi derleniyor..." -ForegroundColor Yellow
    dotnet publish $projectPath `
        -c Release `
        -r win-x64 `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:PublishProfile=Somnia-win-x64 `
        -p:AssemblyName=Somnia `
        --verbosity minimal
    if ($LASTEXITCODE -ne 0) {
        throw "Somnia derleme/yayınlama işlemi başarısız oldu (Kod: $LASTEXITCODE)."
    }
}

$publishedExe = Join-Path $publishDir "Somnia.exe"
if (-not (Test-Path $publishedExe)) {
    throw "Yayınlanan Somnia.exe bulunamadı: $publishedExe"
}

# 2. Çalışan Somnia örneği varsa temizce kapat. // Gracefully stop any running Somnia instance before copying files.
Write-Host "[2/5] Çalışan Somnia süreçleri kontrol ediliyor..." -ForegroundColor Yellow
$running = Get-Process -Name "Somnia" -ErrorAction SilentlyContinue
if ($running) {
    $running | Stop-Process -Force
    Start-Sleep -Milliseconds 800
}

# 3. Uygulama dosyalarını %LOCALAPPDATA%\Programs\Somnia içine kopyala. // Copy binaries to standard user Programs directory.
Write-Host "[3/5] Program dosyaları kuruluyor: $installDir" -ForegroundColor Yellow
New-Item -ItemType Directory -Force -Path $installDir | Out-Null
Copy-Item -Path (Join-Path $publishDir "*") -Destination $installDir -Recurse -Force
if (Test-Path $iconSource) {
    Copy-Item -Path $iconSource -Destination $installedIcon -Force
}
if (Test-Path $uninstallScriptSource) {
    Copy-Item -Path $uninstallScriptSource -Destination $installedUninstallScript -Force
}

# 4. Başlat Menüsü ve Masaüstü kısayollarını oluştur. // Create Start Menu and Desktop shortcuts.
Write-Host "[4/5] Başlat Menüsü ve Masaüstü kısayolları oluşturuluyor..." -ForegroundColor Yellow
$wshShell = New-Object -ComObject WScript.Shell

function New-SomniaShortcut([string]$shortcutPath) {
    $shortcut = $wshShell.CreateShortcut($shortcutPath)
    $shortcut.TargetPath = $installedExe
    $shortcut.WorkingDirectory = $installDir
    $shortcut.Description = "Somnia Kişisel Komuta Merkezi"
    if (Test-Path $installedIcon) {
        $shortcut.IconLocation = "$installedIcon,0"
    }
    $shortcut.Save()
}

New-SomniaShortcut $startMenuShortcut
if (-not $NoDesktopShortcut) {
    New-SomniaShortcut $desktopShortcut
}

# 5. Program Ekle/Kaldır ve Windows Başlangıç kayıtlarını ekle. // Register Uninstall entry and Windows startup key.
Write-Host "[5/5] Windows Program Ekle/Kaldır ve başlangıç kaydı yapılandırılıyor..." -ForegroundColor Yellow

$installSizeKb = [int]([Math]::Ceiling(((Get-ChildItem -Path $installDir -Recurse -File | Measure-Object -Property Length -Sum).Sum) / 1024))
$uninstallRegPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Somnia"
New-Item -Path $uninstallRegPath -Force | Out-Null
Set-ItemProperty -Path $uninstallRegPath -Name "DisplayName" -Value "Somnia"
Set-ItemProperty -Path $uninstallRegPath -Name "DisplayVersion" -Value "2.0.0"
Set-ItemProperty -Path $uninstallRegPath -Name "Publisher" -Value "Muhammed Sali"
Set-ItemProperty -Path $uninstallRegPath -Name "InstallLocation" -Value $installDir
Set-ItemProperty -Path $uninstallRegPath -Name "DisplayIcon" -Value $installedIcon
Set-ItemProperty -Path $uninstallRegPath -Name "InstallDate" -Value (Get-Date -Format "yyyyMMdd")
Set-ItemProperty -Path $uninstallRegPath -Name "EstimatedSize" -Value $installSizeKb -Type DWord
Set-ItemProperty -Path $uninstallRegPath -Name "NoModify" -Value 1 -Type DWord
Set-ItemProperty -Path $uninstallRegPath -Name "NoRepair" -Value 1 -Type DWord
Set-ItemProperty -Path $uninstallRegPath -Name "UninstallString" -Value "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$installedUninstallScript`""

$runRegPath = "HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Run"
if (-not $DisableAutoStart) {
    # Windows açılışında pencere açmadan sistem tepsisinde hazır bekler. // Launches silently in system tray at Windows logon.
    Set-ItemProperty -Path $runRegPath -Name "FluentFlyout" -Value "`"$installedExe`" --background"

    # FluentFlyout settings.xml içinde de Startup ayarını senkronize et (varsa). // Sync Startup flag in settings.xml if present.
    $settingsXmlPath = Join-Path $env:APPDATA "FluentFlyout\settings.xml"
    if (Test-Path $settingsXmlPath) {
        try {
            [xml]$xml = Get-Content -Path $settingsXmlPath -Raw
            if ($xml.UserSettings.Startup) {
                $xml.UserSettings.Startup = "true"
                $xml.Save($settingsXmlPath)
            }
        }
        catch {
            # Ayar dosyası okunamazsa kurulumu durdurma. // Do not fail install if settings.xml is unavailable.
        }
    }
}
else {
    Remove-ItemProperty -Path $runRegPath -Name "FluentFlyout" -ErrorAction SilentlyContinue
}

Write-Host ""
Write-Host "Kurulum başarıyla tamamlandı!" -ForegroundColor Green
Write-Host "  Kurulum dizini : $installDir"
Write-Host "  Başlat Menüsü  : $startMenuShortcut"
if (-not $NoDesktopShortcut) {
    Write-Host "  Masaüstü       : $desktopShortcut"
}
Write-Host "  Otomatik açılış: $(if ($DisableAutoStart) { 'Kapalı' } else { 'Açık (Arka planda sistem tepsisi)' })"
Write-Host ""

if (-not $NoLaunch) {
    Start-Process -FilePath $installedExe -WorkingDirectory $installDir
}
