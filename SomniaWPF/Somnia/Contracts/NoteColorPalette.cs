// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

namespace SomniaWPF.Somnia.Contracts;

// Not kartları için tanımlı tek bir renk seçeneği.
// Single color swatch definition for note cards and pickers.
public sealed record NoteColorOption(
    string Name,
    string AccentHex,
    bool IsDefault = false);

// Somnia Notlar modülü için erişilebilir ve tema uyumlu renk paleti (tek doğruluk kaynağı).
// Single source of truth for Somnia Notes curated color palette across Dark, Light, and RGB Wave themes.
public static class NoteColorPalette
{
    public const string DefaultColorHex = "";

    public static IReadOnlyList<NoteColorOption> Items { get; } =
    [
        new("Varsayılan", DefaultColorHex, IsDefault: true),
        new("Altın", "#F59E0B"),
        new("Mercan", "#EF4444"),
        new("Zümrüt", "#10B981"),
        new("Turkuaz", "#14B8A6"),
        new("Gökyüzü", "#38BDF8"),
        new("Eflatun", "#A855F7"),
        new("Gül", "#EC4899")
    ];

    // Verilen renk kodunu normalleştirir; boşsa varsayılan döndürür.
    // Normalizes a hex color string, returning empty string for default/neutral notes.
    public static string Normalize(string? colorHex) =>
        string.IsNullOrWhiteSpace(colorHex) ? DefaultColorHex : colorHex.Trim();
}
