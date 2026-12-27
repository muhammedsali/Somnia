// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Classes.Settings;
using SomniaWPF.Somnia.Theming;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using static SomniaWPF.Classes.NativeMethods;

namespace SomniaWPF.Classes;

// Medya açılır penceresi için Windows DWM Akrilik bulanıklık ve şeffaflık (opaklık) efektini yönetir.
// Manages Windows DWM Acrylic blur and opacity translucency for the media flyout window.
public static class WindowBlurHelper
{
    // Belirtilen pencereye kullanıcının seçtiği Akrilik Bulanıklık Opaklığı (0-255) ile akrilik efekt uygular.
    // Applies Acrylic blur to the specified window using the configured AcrylicBlurOpacity (0-255).
    public static void EnableBlur(Window window, uint? blurOpacityOverride = null)
    {
        if (window is null)
        {
            return;
        }

        WindowInteropHelper windowHelper = new(window);
        if (windowHelper.Handle == IntPtr.Zero)
        {
            return;
        }

        uint blurOpacity = Math.Clamp(blurOpacityOverride ?? SettingsManager.Current.AcrylicBlurOpacity, 0u, 255u);
        uint blurBackgroundColor = GetBackdropTintColorBgr();

        ApplyAccentPolicy(windowHelper.Handle, AccentState.ACCENT_ENABLE_ACRYLICBLURBEHIND, blurOpacity, blurBackgroundColor);
    }

    // Belirtilen penceredeki akrilik bulanıklık efektini kapatır.
    // Disables the Acrylic blur effect on the specified window.
    public static void DisableBlur(Window window)
    {
        if (window is null)
        {
            return;
        }

        WindowInteropHelper windowHelper = new(window);
        if (windowHelper.Handle == IntPtr.Zero)
        {
            return;
        }

        ApplyAccentPolicy(windowHelper.Handle, AccentState.ACCENT_DISABLED, 0u, 0u);
    }

    // Akrilik efekt açık olan tüm pencerelerin opaklığını kaydırıcı değiştikçe anında günceller.
    // Immediately updates blur opacity across all eligible Acrylic windows when the slider changes.
    public static void AdjustBlurOpacityForAllWindows(uint newBlurOpacity)
    {
        uint clampedOpacity = Math.Clamp(newBlurOpacity, 0u, 255u);
        uint blurBackgroundColor = GetBackdropTintColorBgr();

        foreach (Window window in Application.Current.Windows)
        {
            if (window is null || !ShouldHaveAcrylicBlur(window))
            {
                continue;
            }

            WindowInteropHelper windowHelper = new(window);
            if (windowHelper.Handle == IntPtr.Zero)
            {
                continue;
            }

            ApplyAccentPolicy(
                windowHelper.Handle,
                AccentState.ACCENT_ENABLE_ACRYLICBLURBEHIND,
                clampedOpacity,
                blurBackgroundColor);
        }
    }

    private static uint GetBackdropTintColorBgr() =>
        ThemeManager.CurrentMode == SomniaThemeMode.Light ? 0xF3F3F3u : 0x181820u;

    private static void ApplyAccentPolicy(IntPtr handle, AccentState state, uint opacity, uint bgrColor)
    {
        AccentPolicy accent = new()
        {
            AccentState = state,
            GradientColor = state == AccentState.ACCENT_DISABLED ? 0u : (opacity << 24) | (bgrColor & 0xFFFFFFu)
        };

        int accentStructSize = Marshal.SizeOf(accent);
        IntPtr accentPtr = Marshal.AllocHGlobal(accentStructSize);
        try
        {
            Marshal.StructureToPtr(accent, accentPtr, false);

            WindowCompositionAttributeData data = new()
            {
                Attribute = WindowCompositionAttribute.WCA_ACCENT_POLICY,
                SizeOfData = accentStructSize,
                Data = accentPtr
            };

            SetWindowCompositionAttribute(handle, ref data);
        }
        finally
        {
            Marshal.FreeHGlobal(accentPtr);
        }
    }

    // Hangi pencerelerin akrilik bulanıklık opaklığından etkileneceğini belirler.
    // Determines which windows receive the Acrylic blur opacity setting.
    private static bool ShouldHaveAcrylicBlur(Window window) =>
        window.GetType().Name switch
        {
            "MainWindow" => SettingsManager.Current.MediaFlyoutAcrylicWindowEnabled,
            _ => false
        };
}
