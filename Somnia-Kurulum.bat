@echo off
chcp 65001 >nul
title Somnia Windows Kurulumu

echo.
echo ==================================================
echo   Somnia - Windows Masaustu Kurulum ve Guncelleme
echo ==================================================
echo.

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0installer\Install-Somnia.ps1"

if %ERRORLEVEL% neq 0 (
    echo.
    echo Kurulum sirasinda bir hata olustu.
    pause
    exit /b %ERRORLEVEL%
)

echo.
echo Kurulum tamamlandi! Somnia baslatildi.
timeout /t 3 /nobreak >nul
exit /b 0
