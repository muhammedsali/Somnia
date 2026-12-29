// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Somnia.Contracts;

namespace SomniaWPF.Somnia.Data.Entities;

// Günlük Vitir ve nafile ibadet kayıtlarını tutan SQLite varlığı.
// SQLite entity tracking optional daily extra prayers (Witr, Duha, Tahajjud, Awwabin).
public sealed class PrayerExtraLogEntity
{
    public int Id { get; set; }

    // Yerel ibadet tarihi. // Local date the extra prayer was performed.
    public DateOnly Date { get; set; }

    // Ek namaz türü (Vitir, Kuşluk, Teheccüd, Evvabin). // Extra prayer kind.
    public ExtraPrayerKind ExtraKind { get; set; }

    // İşaretlenme zamanı (UTC). // Completion timestamp (UTC).
    public DateTime CompletedAt { get; set; }
}
