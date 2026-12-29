// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Somnia.Contracts;

namespace SomniaWPF.Somnia.Data.Entities;

// Kaza namazı borç ve tamamlanma sayaçlarını vakit bazında saklayan SQLite varlığı.
// SQLite entity persisting remaining and completed Qaza (missed prayer) counts per prayer slot.
public sealed class PrayerQazaEntity
{
    // Birincil anahtar: kaza vakit türü (Sabah..Vitir). // Primary key: Qaza prayer slot (Sabah..Witr).
    public QazaPrayerSlot PrayerSlot { get; set; }

    // Kalan kaza borcu adedi. // Remaining Qaza prayer count to make up.
    public int RemainingCount { get; set; }

    // Şimdiye kadar kılınmış toplam kaza adedi. // Total Qaza prayers completed so far.
    public int CompletedCount { get; set; }

    // Son güncelleme zamanı (UTC). // Last updated timestamp (UTC).
    public DateTime UpdatedAt { get; set; }
}
