// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

namespace SomniaWPF.Somnia.Theming;

// UI çerçevesinden bağımsız ARGB renk değeri.
// UI-framework-agnostic ARGB color value.
public readonly record struct RgbColorValue(byte A, byte R, byte G, byte B);

// RGB klavye dalgası arka planının tek bir animasyon karesindeki renk ve konum durumu.
// Color and position snapshot for a single animation frame of the RGB keyboard-wave background.
public sealed record RgbWaveFrame(
    RgbColorValue Stop0,
    RgbColorValue Stop1,
    RgbColorValue Stop2,
    RgbColorValue Stop3,
    RgbColorValue Stop4,
    RgbColorValue GlowPrimary,
    RgbColorValue GlowSecondary,
    RgbColorValue HeroBorder,
    double GlowPrimaryX,
    double GlowPrimaryY,
    double GlowSecondaryX,
    double GlowSecondaryY);
