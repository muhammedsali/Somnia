// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

namespace SomniaWPF.Somnia.Contracts;

// Günlük 5 farz namaz vakti (kanonik sıra: Sabah, Öğle, İkindi, Akşam, Yatsı).
// The five obligatory daily prayers in canonical chronological order.
public enum DailyPrayerSlot
{
    Sabah = 0,
    Ogle = 1,
    Ikindi = 2,
    Aksam = 3,
    Yatsi = 4
}

// Bir namaz vaktinin eda edilme durumu. // Completion status for a single daily prayer slot.
public enum PrayerCompletionStatus
{
    NotPrayed = 0,
    OnTime = 1,
    Congregation = 2,
    Qaza = 3,
    Excused = 4
}

// Günlük isteğe bağlı vacip ve nafile namaz türleri. // Optional daily wajib and nafl extra prayers.
public enum ExtraPrayerKind
{
    Vitir = 0,
    Duha = 1,
    Teheccud = 2,
    Evvabin = 3
}

// Kaza namazı defteri için 6 vakit kalemi (5 farz + Vitir vacip).
// Six prayer categories tracked in the Qaza (missed prayer) ledger (5 fard + Witr wajib).
public enum QazaPrayerSlot
{
    Sabah = 0,
    Ogle = 1,
    Ikindi = 2,
    Aksam = 3,
    Yatsi = 4,
    Vitir = 5
}

// Analitik hesaplayıcı için veritabanından bağımsız saf namaz kaydı anlık görüntüsü.
// Pure persistence-agnostic log snapshot used by the analytics calculator.
public sealed record PrayerDayLogSnapshot(
    DateOnly Date,
    DailyPrayerSlot Slot,
    PrayerCompletionStatus Status,
    bool SunnahCompleted);

// Tek bir farz namaz vaktinin seçili gündeki takip kaydı.
// Tracking state for a single daily fard prayer slot on a given date.
public sealed record PrayerSlotRecord(
    DailyPrayerSlot Slot,
    PrayerCompletionStatus Status,
    bool SunnahCompleted,
    DateTime? UpdatedAt)
{
    public bool IsCompleted => PrayerTrackingMetadata.IsCompletedStatus(Status);

    public bool IsPerformed => PrayerTrackingMetadata.IsPerformedStatus(Status);
}

// Günlük isteğe bağlı vacip/nafile ibadet anahtarı.
// Toggleable daily extra prayer record (Witr, Duha, Tahajjud, Awwabin).
public sealed record PrayerExtraRecord(
    ExtraPrayerKind Kind,
    string DisplayName,
    string Subtitle,
    bool IsCompleted);

// Tek bir günün 5 vakit namaz ve ek ibadet özeti.
// Complete daily prayer tracking summary for a specific date.
public sealed record PrayerDaySummary(
    DateOnly Date,
    IReadOnlyList<PrayerSlotRecord> Slots,
    IReadOnlyList<PrayerExtraRecord> Extras,
    int CompletedCount,
    int PerformedCount,
    int OnTimeCount,
    int CongregationCount,
    int QazaCount,
    int ExcusedCount,
    int SunnahCount)
{
    public int TotalCount => 5;

    public double CompletionPercent => Math.Round((double)CompletedCount * 100.0 / 5.0, 0);

    public bool IsPerfectDay => CompletedCount == 5;
}

// Son 7 gün 5 vakit matrisinde tek bir hücre.
// Single cell in the 7-day × 5-prayer visual rhythm matrix.
public sealed record PrayerMatrixCell(
    DateOnly Date,
    DailyPrayerSlot Slot,
    PrayerCompletionStatus Status,
    bool SunnahCompleted,
    bool IsToday,
    bool IsSelectedDay)
{
    public bool IsCompleted => PrayerTrackingMetadata.IsCompletedStatus(Status);

    public string StatusLabel => PrayerTrackingMetadata.GetStatusLabel(Status);
}

// Son 7 gün matrisi için bir namaz vaktinin satırı.
// Row representing one daily prayer across the last 7 days.
public sealed record PrayerMatrixRow(
    DailyPrayerSlot Slot,
    string DisplayName,
    IReadOnlyList<PrayerMatrixCell> Cells);

// Son 7 gün matrisindeki gün sütun başlığı.
// Day column header for the 7-day matrix.
public sealed record PrayerMatrixDayHeader(
    DateOnly Date,
    string ShortDayLabel,
    string DayNumberLabel,
    bool IsToday,
    bool IsSelectedDay,
    int CompletedCount);

// 28 günlük devamlılık ısı haritasındaki tek bir gün hücresi.
// Single day tile inside the 28-day consistency heatmap.
public sealed record PrayerHeatmapCell(
    DateOnly Date,
    string ShortLabel,
    string Tooltip,
    int CompletedCount,
    int IntensityLevel,
    bool IsToday,
    bool IsSelectedDay,
    bool IsExcusedDay);

// Tek bir namaz vaktinin dönem içi başarı istatistiği.
// Per-prayer completion breakdown across the active analytics window.
public sealed record PrayerSlotAnalytics(
    DailyPrayerSlot Slot,
    string DisplayName,
    int PerformedCount,
    int EligibleDays,
    int OnTimeCount,
    int CongregationCount,
    int QazaCount,
    int SunnahCount,
    double CompletionRatePercent)
{
    public string RateLabel => $"%{(int)Math.Round(CompletionRatePercent)}";
}

// Seri, devamlılık oranı, vakit bazlı analiz, 7 günlük matris ve 28 günlük ısı haritası özeti.
// Complete prayer consistency analytics including streaks, rates, matrix, and 28-day heatmap.
public sealed record PrayerAnalyticsSummary(
    int CurrentStreakDays,
    int BestStreakDays,
    int ActiveWindowDays,
    int TotalPerformedInWindow,
    int TotalEligibleInWindow,
    double WindowCompletionPercent,
    int CongregationCountInWindow,
    double CongregationRatePercent,
    int SunnahCountInWindow,
    DailyPrayerSlot? StrongestSlot,
    DailyPrayerSlot? NeedsFocusSlot,
    string InsightMessage,
    IReadOnlyList<PrayerSlotAnalytics> SlotStats,
    IReadOnlyList<PrayerMatrixDayHeader> LastSevenDayHeaders,
    IReadOnlyList<PrayerMatrixRow> LastSevenDayMatrix,
    IReadOnlyList<PrayerHeatmapCell> Last28DayHeatmap);

// Kaza namazı defterinde tek bir vakit kalemi.
// Single prayer slot entry in the Qaza (missed prayer) ledger.
public sealed record PrayerQazaSlotSummary(
    QazaPrayerSlot Slot,
    string DisplayName,
    int RemainingCount,
    int CompletedCount);

// Tüm kaza namazı defterinin toplu özeti.
// Aggregate summary of the 6-slot Qaza prayer ledger.
public sealed record PrayerQazaLedgerSummary(
    IReadOnlyList<PrayerQazaSlotSummary> Slots,
    int TotalRemaining,
    int TotalCompleted,
    int EstimatedDaysAtOneDayPerDay);

// Namaz Takibi ekranının tek seferde yüklediği kapsamlı anlık özet.
// Comprehensive tracking overview returned for the Prayer Tracking view.
public sealed record PrayerTrackingOverview(
    DateOnly Today,
    DateOnly SelectedDate,
    PrayerDaySummary SelectedDay,
    PrayerDaySummary TodaySummary,
    PrayerAnalyticsSummary Analytics,
    PrayerQazaLedgerSummary QazaLedger);

// Namaz vakti, durum etiketi, rekat bilgisi ve ek ibadet tanımları için merkezi meta veri yardımcısı.
// Centralized domain metadata helper for Turkish prayer labels, rekat summaries, and status helpers.
public static class PrayerTrackingMetadata
{
    public static IReadOnlyList<DailyPrayerSlot> AllDailySlots { get; } =
    [
        DailyPrayerSlot.Sabah,
        DailyPrayerSlot.Ogle,
        DailyPrayerSlot.Ikindi,
        DailyPrayerSlot.Aksam,
        DailyPrayerSlot.Yatsi
    ];

    public static IReadOnlyList<ExtraPrayerKind> AllExtraKinds { get; } =
    [
        ExtraPrayerKind.Vitir,
        ExtraPrayerKind.Duha,
        ExtraPrayerKind.Teheccud,
        ExtraPrayerKind.Evvabin
    ];

    public static IReadOnlyList<QazaPrayerSlot> AllQazaSlots { get; } =
    [
        QazaPrayerSlot.Sabah,
        QazaPrayerSlot.Ogle,
        QazaPrayerSlot.Ikindi,
        QazaPrayerSlot.Aksam,
        QazaPrayerSlot.Yatsi,
        QazaPrayerSlot.Vitir
    ];

    public static bool IsCompletedStatus(PrayerCompletionStatus status) =>
        status != PrayerCompletionStatus.NotPrayed;

    public static bool IsPerformedStatus(PrayerCompletionStatus status) =>
        status is PrayerCompletionStatus.OnTime
            or PrayerCompletionStatus.Congregation
            or PrayerCompletionStatus.Qaza;

    public static string GetDisplayName(DailyPrayerSlot slot) =>
        slot switch
        {
            DailyPrayerSlot.Sabah => "Sabah",
            DailyPrayerSlot.Ogle => "Öğle",
            DailyPrayerSlot.Ikindi => "İkindi",
            DailyPrayerSlot.Aksam => "Akşam",
            DailyPrayerSlot.Yatsi => "Yatsı",
            _ => slot.ToString()
        };

    public static string GetShortName(DailyPrayerSlot slot) =>
        slot switch
        {
            DailyPrayerSlot.Sabah => "Sabah",
            DailyPrayerSlot.Ogle => "Öğle",
            DailyPrayerSlot.Ikindi => "İkindi",
            DailyPrayerSlot.Aksam => "Akşam",
            DailyPrayerSlot.Yatsi => "Yatsı",
            _ => slot.ToString()
        };

    public static string GetRekatSummary(DailyPrayerSlot slot, bool isFriday = false) =>
        slot switch
        {
            DailyPrayerSlot.Sabah => "2 Sünnet • 2 Farz",
            DailyPrayerSlot.Ogle => isFriday
                ? "Cuma • 4 İlk • 2 Farz • 4 Son"
                : "4 İlk • 4 Farz • 2 Son Sünnet",
            DailyPrayerSlot.Ikindi => "4 Sünnet • 4 Farz",
            DailyPrayerSlot.Aksam => "3 Farz • 2 Sünnet",
            DailyPrayerSlot.Yatsi => "4 İlk • 4 Farz • 2 Son • 3 Vitir",
            _ => string.Empty
        };

    public static PrayerName ToPrayerName(DailyPrayerSlot slot) =>
        slot switch
        {
            DailyPrayerSlot.Sabah => PrayerName.Fajr,
            DailyPrayerSlot.Ogle => PrayerName.Dhuhr,
            DailyPrayerSlot.Ikindi => PrayerName.Asr,
            DailyPrayerSlot.Aksam => PrayerName.Maghrib,
            DailyPrayerSlot.Yatsi => PrayerName.Isha,
            _ => PrayerName.Fajr
        };

    public static string GetStatusLabel(PrayerCompletionStatus status) =>
        status switch
        {
            PrayerCompletionStatus.OnTime => "Vaktinde",
            PrayerCompletionStatus.Congregation => "Cemaatle",
            PrayerCompletionStatus.Qaza => "Kaza",
            PrayerCompletionStatus.Excused => "Mazeretli",
            _ => "Kılınmadı"
        };

    public static string GetExtraDisplayName(ExtraPrayerKind kind) =>
        kind switch
        {
            ExtraPrayerKind.Vitir => "Vitir (Vacip)",
            ExtraPrayerKind.Duha => "Kuşluk (Duha)",
            ExtraPrayerKind.Teheccud => "Teheccüd",
            ExtraPrayerKind.Evvabin => "Evvabin",
            _ => kind.ToString()
        };

    public static string GetExtraSubtitle(ExtraPrayerKind kind) =>
        kind switch
        {
            ExtraPrayerKind.Vitir => "3 rekat • Yatsı sonrası",
            ExtraPrayerKind.Duha => "Kuşluk vakti nafile",
            ExtraPrayerKind.Teheccud => "Gece ibadeti",
            ExtraPrayerKind.Evvabin => "Akşam sonrası nafile",
            _ => string.Empty
        };

    public static string GetQazaDisplayName(QazaPrayerSlot slot) =>
        slot switch
        {
            QazaPrayerSlot.Sabah => "Sabah",
            QazaPrayerSlot.Ogle => "Öğle",
            QazaPrayerSlot.Ikindi => "İkindi",
            QazaPrayerSlot.Aksam => "Akşam",
            QazaPrayerSlot.Yatsi => "Yatsı",
            QazaPrayerSlot.Vitir => "Vitir",
            _ => slot.ToString()
        };

    // Empatik ve teşvik edici günlük ilerleme mesajı üretir (suçluluk hissettirmeden motive eder).
    // Produces a calm, empathetic Turkish motivation message based on daily completion count.
    public static string BuildDailyEncouragement(int completedCount, int congregationCount, bool isToday)
    {
        if (completedCount >= 5)
        {
            return congregationCount > 0
                ? $"Elhamdülillah! 5 vakit tamamlandı ({congregationCount} vakit cemaatle)."
                : "Elhamdülillah! Günün 5 vakti eksiksiz tamamlandı.";
        }

        if (completedCount == 0)
        {
            return isToday
                ? "Kıldığın vakte tek tıkla dokunarak bugünkü takibine başlayabilirsin."
                : "Bu gün için henüz kayıt girilmemiş; dilediğin vakti işaretleyebilirsin.";
        }

        int remaining = 5 - completedCount;
        return isToday
            ? $"{completedCount}/5 vakit işaretlendi — kalan {remaining} vakit için güzel bir ritimdesin."
            : $"Bu gün {completedCount}/5 vakit kaydedilmiş.";
    }
}
