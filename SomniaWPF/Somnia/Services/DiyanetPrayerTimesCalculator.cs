// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Services.Interfaces;

namespace SomniaWPF.Somnia.Services;

// Diyanet İşleri Başkanlığı astronomik açıları ve temkin kurallarıyla %100 çevrimdışı namaz vakti hesaplayıcı.
// 100% offline prayer times calculator using Turkish Diyanet astronomical angles and temkin adjustments.
public sealed class DiyanetPrayerTimesCalculator : IPrayerTimesCalculator
{
    // Diyanet İşleri Başkanlığı standart güneş açıları (derece).
    // Standard Turkish Diyanet solar depression angles (degrees).
    private const double FajrAngleDegrees = 18.0;
    private const double SunriseSunsetAngleDegrees = 0.8333;
    private const double IshaAngleDegrees = 17.0;

    // Diyanet İşleri Başkanlığı standart temkin dakikaları.
    // Standard Diyanet safety (temkin) minute adjustments.
    private const int DiyanetSunriseTemkinMinutes = -7;
    private const int DiyanetDhuhrTemkinMinutes = 5;
    private const int DiyanetAsrTemkinMinutes = 4;
    private const int DiyanetMaghribTemkinMinutes = 7;

    private static readonly string[] TurkishHijriMonths =
    [
        "Muharrem",
        "Safer",
        "Rebiülevvel",
        "Rebiülahir",
        "Cemaziyelevvel",
        "Cemaziyelahir",
        "Recep",
        "Şaban",
        "Ramazan",
        "Şevval",
        "Zilkade",
        "Zilhicce"
    ];

    public PrayerTimesDaySchedule CalculateDay(
        PrayerCityInfo city,
        DateOnly date,
        PrayerSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(city);

        double julianDate = ToJulianDate(date.Year, date.Month, date.Day) - (city.Longitude / (15.0 * 24.0));

        // Güneş konumu (öğle, sabah, ikindi ve akşam saatleri için ayrı faz yaklaşımlarıyla yüksek doğruluk).
        // Compute solar coordinates at representative day fractions for sub-minute precision.
        double fajrHours = ComputeSunAngleTime(julianDate, 5.0 / 24.0, city.Latitude, FajrAngleDegrees, isRising: true);
        double sunriseHours = ComputeSunAngleTime(julianDate, 6.0 / 24.0, city.Latitude, SunriseSunsetAngleDegrees, isRising: true);
        double dhuhrHours = ComputeMidDay(julianDate, 12.0 / 24.0);
        double asrHours = ComputeAsrTime(julianDate, 13.0 / 24.0, city.Latitude, shadowFactor: 1.0);
        double maghribHours = ComputeSunAngleTime(julianDate, 18.0 / 24.0, city.Latitude, SunriseSunsetAngleDegrees, isRising: false);
        double ishaHours = ComputeSunAngleTime(julianDate, 19.0 / 24.0, city.Latitude, IshaAngleDegrees, isRising: false);

        // Boylam ve UTC saat dilimine göre yerel saate dönüştür.
        // Convert solar hours to local wall-clock hours using city longitude and UTC offset.
        double tzShift = city.UtcOffsetHours - (city.Longitude / 15.0);

        DateTime fajr = BuildLocalDateTime(date, fajrHours + tzShift, settings?.FajrOffsetMinutes ?? 0);
        DateTime sunrise = BuildLocalDateTime(date, sunriseHours + tzShift, DiyanetSunriseTemkinMinutes + (settings?.SunriseOffsetMinutes ?? 0));
        DateTime dhuhr = BuildLocalDateTime(date, dhuhrHours + tzShift, DiyanetDhuhrTemkinMinutes + (settings?.DhuhrOffsetMinutes ?? 0));
        DateTime asr = BuildLocalDateTime(date, asrHours + tzShift, DiyanetAsrTemkinMinutes + (settings?.AsrOffsetMinutes ?? 0));
        DateTime maghrib = BuildLocalDateTime(date, maghribHours + tzShift, DiyanetMaghribTemkinMinutes + (settings?.MaghribOffsetMinutes ?? 0));
        DateTime isha = BuildLocalDateTime(date, ishaHours + tzShift, settings?.IshaOffsetMinutes ?? 0);

        PrayerTimeEntry[] entries =
        [
            new(PrayerName.Fajr, GetTurkishName(PrayerName.Fajr), fajr, false, false, false),
            new(PrayerName.Sunrise, GetTurkishName(PrayerName.Sunrise), sunrise, false, false, false),
            new(PrayerName.Dhuhr, GetTurkishName(PrayerName.Dhuhr), dhuhr, false, false, false),
            new(PrayerName.Asr, GetTurkishName(PrayerName.Asr), asr, false, false, false),
            new(PrayerName.Maghrib, GetTurkishName(PrayerName.Maghrib), maghrib, false, false, false),
            new(PrayerName.Isha, GetTurkishName(PrayerName.Isha), isha, false, false, false)
        ];

        return new PrayerTimesDaySchedule(date, city.Name, entries);
    }

    public string FormatHijriDate(DateOnly date)
    {
        try
        {
            UmAlQuraCalendar hijri = new();
            DateTime dt = date.ToDateTime(TimeOnly.MinValue);
            int day = hijri.GetDayOfMonth(dt);
            int month = hijri.GetMonth(dt);
            int year = hijri.GetYear(dt);
            string monthName = month >= 1 && month <= TurkishHijriMonths.Length
                ? TurkishHijriMonths[month - 1]
                : month.ToString(CultureInfo.InvariantCulture);
            return $"{day} {monthName} {year}";
        }
        catch
        {
            return string.Empty;
        }
    }

    public static string GetTurkishName(PrayerName prayer) =>
        prayer switch
        {
            PrayerName.Fajr => "İmsak",
            PrayerName.Sunrise => "Güneş",
            PrayerName.Dhuhr => "Öğle",
            PrayerName.Asr => "İkindi",
            PrayerName.Maghrib => "Akşam",
            PrayerName.Isha => "Yatsı",
            _ => prayer.ToString()
        };

    private static DateTime BuildLocalDateTime(DateOnly date, double hours, int extraMinutes)
    {
        double roundedMinutes = Math.Round(hours * 60.0) + extraMinutes;
        return date.ToDateTime(TimeOnly.MinValue).AddMinutes(roundedMinutes);
    }

    // Güneş meridyen geçişini (solar noon) saat cinsinden hesaplar.
    // Computes solar noon (mid-day) in fractional hours.
    private static double ComputeMidDay(double julianDate, double dayFraction)
    {
        (_, double equationOfTime) = ComputeSunPosition(julianDate + dayFraction);
        return FixHour(12.0 - equationOfTime);
    }

    // Güneşin belirli ufuk altı açısına ulaştığı saati hesaplar.
    // Computes time when the sun reaches a specified depression angle below the horizon.
    private static double ComputeSunAngleTime(
        double julianDate,
        double dayFraction,
        double latitudeDegrees,
        double depressionAngleDegrees,
        bool isRising)
    {
        (double declDegrees, _) = ComputeSunPosition(julianDate + dayFraction);
        double noon = ComputeMidDay(julianDate, dayFraction);

        double numerator = -SinDeg(depressionAngleDegrees) - (SinDeg(declDegrees) * SinDeg(latitudeDegrees));
        double denominator = CosDeg(declDegrees) * CosDeg(latitudeDegrees);
        double cosHourAngle = Math.Clamp(numerator / denominator, -1.0, 1.0);
        double hourAngleHours = AcosDeg(cosHourAngle) / 15.0;

        return noon + (isRising ? -hourAngleHours : hourAngleHours);
    }

    // İkindi (Asr) namaz vaktini gölge oranı formülüyle hesaplar (Diyanet/Şafii = 1).
    // Computes Asr prayer time using the shadow length factor (Diyanet/Shafi = 1).
    private static double ComputeAsrTime(
        double julianDate,
        double dayFraction,
        double latitudeDegrees,
        double shadowFactor)
    {
        (double declDegrees, _) = ComputeSunPosition(julianDate + dayFraction);
        double angle = -ArccotDeg(shadowFactor + TanDeg(Math.Abs(latitudeDegrees - declDegrees)));
        return ComputeSunAngleTime(julianDate, dayFraction, latitudeDegrees, angle, isRising: false);
    }

    // Düşük hatalı güneş deklinasyonu (derece) ve zaman denklemini (saat) hesaplar (USNO / Meeus).
    // Computes solar declination (degrees) and equation of time (hours) via USNO / Meeus formulas.
    private static (double DeclinationDegrees, double EquationOfTimeHours) ComputeSunPosition(double jd)
    {
        double d = jd - 2451545.0;
        double g = FixAngle(357.529 + (0.98560028 * d));
        double q = FixAngle(280.459 + (0.98564736 * d));
        double l = FixAngle(q + (1.915 * SinDeg(g)) + (0.020 * SinDeg(2.0 * g)));
        double e = 23.439 - (0.00000036 * d);

        double ra = Atan2Deg(CosDeg(e) * SinDeg(l), CosDeg(l)) / 15.0;
        double eqt = (q / 15.0) - FixHour(ra);
        double decl = AsinDeg(SinDeg(e) * SinDeg(l));

        return (decl, eqt);
    }

    private static double ToJulianDate(int year, int month, int day)
    {
        if (month <= 2)
        {
            year -= 1;
            month += 12;
        }

        double a = Math.Floor(year / 100.0);
        double b = 2.0 - a + Math.Floor(a / 4.0);
        return Math.Floor(365.25 * (year + 4716)) + Math.Floor(30.6001 * (month + 1)) + day + b - 1524.5;
    }

    private static double DegToRad(double d) => d * Math.PI / 180.0;
    private static double RadToDeg(double r) => r * 180.0 / Math.PI;
    private static double SinDeg(double d) => Math.Sin(DegToRad(d));
    private static double CosDeg(double d) => Math.Cos(DegToRad(d));
    private static double TanDeg(double d) => Math.Tan(DegToRad(d));
    private static double AsinDeg(double x) => RadToDeg(Math.Asin(Math.Clamp(x, -1.0, 1.0)));
    private static double AcosDeg(double x) => RadToDeg(Math.Acos(Math.Clamp(x, -1.0, 1.0)));
    private static double Atan2Deg(double y, double x) => RadToDeg(Math.Atan2(y, x));
    private static double ArccotDeg(double x) => RadToDeg(Math.Atan(1.0 / x));

    private static double FixAngle(double angle)
    {
        double a = angle % 360.0;
        return a < 0 ? a + 360.0 : a;
    }

    private static double FixHour(double hour)
    {
        double h = hour % 24.0;
        return h < 0 ? h + 24.0 : h;
    }
}
