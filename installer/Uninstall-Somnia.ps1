# Somnia Windows Kaldırma Betiği (Kişisel veritabanını korur)
# Somnia Windows Uninstaller Script (Preserves user's personal SQLite database)

$ErrorActionPreference = "SilentlyContinue"

$installDir = Join-Path $env:LOCALAPPDATA "Programs\Somnia"
$startMenuShortcut = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\Somnia.lnk"
$desktopShortcut = Join-Path ([Environment]::GetFolderPath("Desktop")) "Somnia.lnk"
$uninstallRegPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Somnia"
$runRegPath = "HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Run"

Write-Host "Somnia kaldırılıyor..." -ForegroundColor Yellow

# 1. Çalışan Somnia sürecini kapat. // Stop running Somnia process.
Get-Process -Name "Somnia" | Stop-Process -Force
Start-Sleep -Milliseconds 600

# 2. Kısayolları ve kayıt defteri girdilerini temizle. // Remove shortcuts and registry entries.
Remove-Item -Path $startMenuShortcut -Force
Remove-Item -Path $desktopShortcut -Force
Remove-ItemProperty -Path $runRegPath -Name "FluentFlyout"
Remove-Item -Path $uninstallRegPath -Recurse -Force

# 3. Kurulum klasörünü kaldır (kişisel %LOCALAPPDATA%\Somnia\somnia.db verisi korunur).
# Remove installation folder (user's personal %LOCALAPPDATA%\Somnia\somnia.db data is preserved).
if (Test-Path $installDir) {
    Start-Process -FilePath "cmd.exe" -ArgumentList "/c timeout /t 2 /nobreak >nul & rmdir /s /q `"$installDir`"" -WindowStyle Hidden
}

Write-Host "Somnia başarıyla kaldırıldı. Kişisel verileriniz (%LOCALAPPDATA%\Somnia) korundu." -ForegroundColor Green
