// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Somnia.Contracts;

namespace SomniaWPF.Somnia.Services.Interfaces;

// Şehir seçimi, ayar saklama ve canlı ezan vakti geri sayım özetini yöneten servis sözleşmesi.
// Service contract managing city selection, prayer settings persistence, and live prayer countdown snapshots.
public interface IPrayerTimesService
{
    event Action? SettingsChanged;

    IReadOnlyList<PrayerCityInfo> GetCities();

    PrayerCityInfo ResolveCity(string? cityKey);

    PrayerSettings GetSettings();

    Task SaveSettingsAsync(PrayerSettings settings, CancellationToken cancellationToken = default);

    PrayerTimesSnapshot GetSnapshot(DateTime? nowOverride = null);
}
