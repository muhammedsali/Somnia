// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Somnia.Contracts;

namespace SomniaWPF.Somnia.Data.Entities;

// Günlük 5 farz namaz vaktinin eda durumunu saklayan SQLite varlığı.
// SQLite entity storing daily completion status and Sunnah flag for one of the 5 fard prayers.
public sealed class PrayerLogEntity
{
    public int Id { get; set; }

    // Yerel namaz tarihi (gün bazlı). // Local calendar date of the prayer.
    public DateOnly Date { get; set; }

    // Hangi farz vakit (Sabah, Öğle, İkindi, Akşam, Yatsı). // Which daily prayer slot.
    public DailyPrayerSlot PrayerSlot { get; set; }

    // Vaktinde / Cemaatle / Kaza / Mazeretli durumu. // Completion status for this slot.
    public PrayerCompletionStatus Status { get; set; }

    // Bu vaktin sünnetinin de kılınıp kılınmadığı. // Whether the associated Sunnah prayer was also performed.
    public bool SunnahCompleted { get; set; }

    // Son güncelleme zamanı (UTC). // Last updated timestamp (UTC).
    public DateTime UpdatedAt { get; set; }
}
