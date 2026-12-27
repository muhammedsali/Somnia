// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

namespace SomniaWPF.Somnia.Theming;

// Somnia uygulamasının desteklediği üç ana görsel tema modu.
// The three primary visual theme modes supported by the Somnia application.
public enum SomniaThemeMode
{
    // Hareketli RGB klavye dalgası arka planına sahip koyu cam tema (varsayılan).
    // Dark glass theme with an animated RGB keyboard-style wave background (default).
    RgbWave = 0,

    // Temiz, yüksek kontrastlı beyaz / açık tema.
    // Clean, high-contrast white / light theme.
    Light = 1,

    // Sade, derin siyah / koyu tema.
    // Minimal, deep black / dark theme.
    Dark = 2
}

// Tema tamsayı ayar değerlerini güvenli biçimde SomniaThemeMode değerine dönüştürür.
// Safely normalizes persisted integer theme settings to SomniaThemeMode values.
public static class SomniaThemeModeHelper
{
    public static SomniaThemeMode Normalize(int rawValue) =>
        rawValue switch
        {
            (int)SomniaThemeMode.Light => SomniaThemeMode.Light,
            (int)SomniaThemeMode.Dark => SomniaThemeMode.Dark,
            _ => SomniaThemeMode.RgbWave
        };

    // Hızlı tema değiştirme düğmesi için sonraki temayı döndürür (Siyah -> Beyaz -> RGB Dalga).
    // Returns the next theme in cycle for the quick theme switcher button (Dark -> Light -> RGB Wave).
    public static SomniaThemeMode GetNext(SomniaThemeMode current) =>
        current switch
        {
            SomniaThemeMode.Dark => SomniaThemeMode.Light,
            SomniaThemeMode.Light => SomniaThemeMode.RgbWave,
            _ => SomniaThemeMode.Dark
        };

    // Verilen temanın açık (beyaz) palet kullanıp kullanmadığını döndürür.
    // Returns whether the specified theme uses the light (white) palette.
    public static bool IsLightTheme(SomniaThemeMode mode) => mode == SomniaThemeMode.Light;
}
