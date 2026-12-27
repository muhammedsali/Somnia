// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Somnia.Contracts;

namespace SomniaWPF.Somnia.Services.Interfaces;

// Belirli şehir ve tarih için 6 namaz vaktini astronomik olarak hesaplayan sözleşme.
// Contract for astronomically computing the 6 daily prayer times for a given city and date.
public interface IPrayerTimesCalculator
{
    PrayerTimesDaySchedule CalculateDay(PrayerCityInfo city, DateOnly date, PrayerSettings? settings = null);

    string FormatHijriDate(DateOnly date);
}
