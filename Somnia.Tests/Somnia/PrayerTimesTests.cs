// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Data;
using SomniaWPF.Somnia.Data.Entities;
using SomniaWPF.Somnia.Services;
using Xunit;

namespace Somnia.Tests.Somnia;

// Ezan Vakitleri hesaplayıcı, 81 il kataloğu, gece yarısı devri ve yükseltme slot testleri.
// Tests for Prayer Times calculator, 81-province catalog, midnight rollover, and DB upgrade seeding.
public sealed class PrayerTimesTests
{
    [Fact]
    public void PrayerCityCatalog_ContainsAll81TurkishProvincesAndResolvesFallback()
    {
        IReadOnlyList<PrayerCityInfo> cities = PrayerCityCatalog.Cities;
        int turkeyCount = cities.Count(city => city.Country == "Türkiye");

        Assert.Equal(81, turkeyCount);
        Assert.True(cities.Count >= 88);
        Assert.Equal("İstanbul", PrayerCityCatalog.Resolve("istanbul").Name);
        Assert.Equal("Ankara", PrayerCityCatalog.Resolve("ankara").Name);
        Assert.Equal("Kırklareli", PrayerCityCatalog.Resolve("kirklareli").Name);
        Assert.Equal("Diyarbakır", PrayerCityCatalog.Resolve("diyarbakir").Name);
        Assert.Equal("Mekke", PrayerCityCatalog.Resolve("mekke").Name);

        // Geçersiz veya boş şehir anahtarı İstanbul'a düşmeli. // Unknown or empty key falls back to Istanbul.
        Assert.Equal("istanbul", PrayerCityCatalog.Resolve(null).Key);
        Assert.Equal("istanbul", PrayerCityCatalog.Resolve("bilinmeyen-sehir").Key);
    }

    [Fact]
    public void DiyanetCalculator_IstanbulWinter_ProducesChronologicalDiyanetTimes()
    {
        DiyanetPrayerTimesCalculator calculator = new();
        PrayerCityInfo istanbul = PrayerCityCatalog.Resolve("istanbul");
        DateOnly date = new(2026, 12, 27);

        PrayerTimesDaySchedule schedule = calculator.CalculateDay(istanbul, date, PrayerSettings.Default);

        Assert.Equal(6, schedule.Entries.Count);
        for (int i = 1; i < schedule.Entries.Count; i++)
        {
            Assert.True(
                schedule.Entries[i].Time > schedule.Entries[i - 1].Time,
                $"Expected {schedule.Entries[i].Name} to be after {schedule.Entries[i - 1].Name}");
        }

        DateTime fajr = schedule.Entries.Single(e => e.Name == PrayerName.Fajr).Time;
        DateTime sunrise = schedule.Entries.Single(e => e.Name == PrayerName.Sunrise).Time;
        DateTime dhuhr = schedule.Entries.Single(e => e.Name == PrayerName.Dhuhr).Time;
        DateTime asr = schedule.Entries.Single(e => e.Name == PrayerName.Asr).Time;
        DateTime maghrib = schedule.Entries.Single(e => e.Name == PrayerName.Maghrib).Time;
        DateTime isha = schedule.Entries.Single(e => e.Name == PrayerName.Isha).Time;

        Assert.InRange(fajr.TimeOfDay, new TimeSpan(6, 35, 0), new TimeSpan(7, 5, 0));
        Assert.InRange(sunrise.TimeOfDay, new TimeSpan(8, 10, 0), new TimeSpan(8, 40, 0));
        Assert.InRange(dhuhr.TimeOfDay, new TimeSpan(12, 55, 0), new TimeSpan(13, 20, 0));
        Assert.InRange(asr.TimeOfDay, new TimeSpan(15, 10, 0), new TimeSpan(15, 45, 0));
        Assert.InRange(maghrib.TimeOfDay, new TimeSpan(17, 30, 0), new TimeSpan(18, 0, 0));
        Assert.InRange(isha.TimeOfDay, new TimeSpan(19, 0, 0), new TimeSpan(19, 30, 0));

        string hijri = calculator.FormatHijriDate(date);
        Assert.False(string.IsNullOrWhiteSpace(hijri));
    }

    [Fact]
    public void DiyanetCalculator_IstanbulSummer_ProducesChronologicalLongDayTimes()
    {
        DiyanetPrayerTimesCalculator calculator = new();
        PrayerCityInfo istanbul = PrayerCityCatalog.Resolve("istanbul");
        DateOnly summerDate = new(2026, 6, 21);

        PrayerTimesDaySchedule schedule = calculator.CalculateDay(istanbul, summerDate, PrayerSettings.Default);

        Assert.Equal(6, schedule.Entries.Count);
        for (int i = 1; i < schedule.Entries.Count; i++)
        {
            Assert.True(schedule.Entries[i].Time > schedule.Entries[i - 1].Time);
        }

        DateTime sunrise = schedule.Entries.Single(e => e.Name == PrayerName.Sunrise).Time;
        DateTime maghrib = schedule.Entries.Single(e => e.Name == PrayerName.Maghrib).Time;
        Assert.InRange(sunrise.TimeOfDay, new TimeSpan(5, 15, 0), new TimeSpan(5, 45, 0));
        Assert.InRange(maghrib.TimeOfDay, new TimeSpan(20, 30, 0), new TimeSpan(21, 5, 0));
    }

    [Fact]
    public void DiyanetCalculator_AppliesPerPrayerCalibrationOffsetsAccurately()
    {
        DiyanetPrayerTimesCalculator calculator = new();
        PrayerCityInfo ankara = PrayerCityCatalog.Resolve("ankara");
        DateOnly date = new(2026, 12, 27);

        PrayerTimesDaySchedule baseline = calculator.CalculateDay(ankara, date, PrayerSettings.Default);
        PrayerSettings calibrated = PrayerSettings.Default with
        {
            CityKey = "ankara",
            FajrOffsetMinutes = -3,
            MaghribOffsetMinutes = 5
        };
        PrayerTimesDaySchedule adjusted = calculator.CalculateDay(ankara, date, calibrated);

        Assert.Equal(
            baseline.Entries.Single(e => e.Name == PrayerName.Fajr).Time.AddMinutes(-3),
            adjusted.Entries.Single(e => e.Name == PrayerName.Fajr).Time);
        Assert.Equal(
            baseline.Entries.Single(e => e.Name == PrayerName.Maghrib).Time.AddMinutes(5),
            adjusted.Entries.Single(e => e.Name == PrayerName.Maghrib).Time);
        Assert.Equal(
            baseline.Entries.Single(e => e.Name == PrayerName.Dhuhr).Time,
            adjusted.Entries.Single(e => e.Name == PrayerName.Dhuhr).Time);
    }

    [Fact]
    public void PrayerTimesService_HandlesBeforeFajrMidDayAndAfterIshaRollovers()
    {
        PrayerSettings currentSettings = PrayerSettings.Default;
        PrayerTimesService service = new(
            new DiyanetPrayerTimesCalculator(),
            () => currentSettings,
            updated => currentSettings = updated);

        // 1. Gece yarısından sonra, İmsak'tan önce -> Şu an dünün Yatsı vakti, sıradaki bugünün İmsak vakti.
        // 1. After midnight before Fajr -> Current is yesterday's Isha, next is today's Fajr.
        PrayerTimesSnapshot preFajr = service.GetSnapshot(new DateTime(2026, 12, 27, 2, 30, 0));
        Assert.Equal(PrayerName.Isha, preFajr.CurrentPrayer?.Name);
        Assert.Equal(new DateTime(2026, 12, 26), preFajr.CurrentPrayer?.Time.Date);
        Assert.Equal(PrayerName.Fajr, preFajr.NextPrayer.Name);
        Assert.Equal(new DateTime(2026, 12, 27), preFajr.NextPrayer.Time.Date);
        Assert.Equal(7, preFajr.WeeklySchedule.Count);

        // 2. Gün ortası (14:00) -> Şu an Öğle, sıradaki İkindi. // 2. Mid-day (14:00) -> Current Dhuhr, next Asr.
        PrayerTimesSnapshot midDay = service.GetSnapshot(new DateTime(2026, 12, 27, 14, 0, 0));
        Assert.Equal(PrayerName.Dhuhr, midDay.CurrentPrayer?.Name);
        Assert.Equal(PrayerName.Asr, midDay.NextPrayer.Name);
        Assert.True(midDay.TimeRemaining > TimeSpan.Zero);
        Assert.InRange(midDay.ProgressPercent, 1.0, 99.0);

        // 3. Yatsı sonrası (22:30) -> Şu an bugünün Yatsı vakti, sıradaki yarının İmsak vakti.
        // 3. After Isha (22:30) -> Current is today's Isha, next is tomorrow's Fajr.
        PrayerTimesSnapshot postIsha = service.GetSnapshot(new DateTime(2026, 12, 27, 22, 30, 0));
        Assert.Equal(PrayerName.Isha, postIsha.CurrentPrayer?.Name);
        Assert.Equal(new DateTime(2026, 12, 27), postIsha.CurrentPrayer?.Time.Date);
        Assert.Equal(PrayerName.Fajr, postIsha.NextPrayer.Name);
        Assert.Equal(new DateTime(2026, 12, 28), postIsha.NextPrayer.Time.Date);
    }

    [Fact]
    public async Task PrayerTimesService_SaveSettings_UpdatesAndRaisesSettingsChanged()
    {
        PrayerSettings stored = PrayerSettings.Default;
        PrayerTimesService service = new(
            new DiyanetPrayerTimesCalculator(),
            () => stored,
            updated => stored = updated);

        int changedEvents = 0;
        service.SettingsChanged += () => changedEvents++;

        await service.SaveSettingsAsync(stored with { CityKey = "izmir", ShowInTaskbar = false });

        Assert.Equal(1, changedEvents);
        Assert.Equal("izmir", service.GetSettings().CityKey);
        Assert.False(service.GetSettings().ShowInTaskbar);
        Assert.Equal("İzmir", service.GetSnapshot(new DateTime(2026, 12, 27, 14, 0, 0)).City.Name);
    }

    [Fact]
    public void PrayerTimesSnapshot_FormatsCompactAndDigitalCountdownsClearly()
    {
        PrayerCityInfo city = PrayerCityCatalog.Resolve("istanbul");
        DateTime now = new(2026, 12, 27, 15, 30, 0);
        PrayerTimeEntry next = new(PrayerName.Maghrib, "Akşam", now.AddHours(2).AddMinutes(15), false, true, false);

        PrayerTimesSnapshot hoursLeft = new(city, now, null, next, new TimeSpan(2, 15, 0), 40, [next], [], "", PrayerSettings.Default);
        Assert.Equal("2 sa 15 dk", hoursLeft.CompactRemainingText);
        Assert.Equal("02:15:00", hoursLeft.DigitalCountdownText);
        Assert.StartsWith("Akşam ", hoursLeft.TaskbarHeaderText);

        PrayerTimesSnapshot minsLeft = hoursLeft with { TimeRemaining = new TimeSpan(0, 42, 0) };
        Assert.Equal("42 dk kaldı", minsLeft.CompactRemainingText);

        PrayerTimesSnapshot secsLeft = hoursLeft with { TimeRemaining = new TimeSpan(0, 0, 45) };
        Assert.Equal("45 sn kaldı", secsLeft.CompactRemainingText);
    }

    [Fact]
    public async Task SomniaDatabaseInitializer_ExistingEightSlotDatabase_AssignsPrayerToFreeSlotWithoutCollision()
    {
        string dir = Path.Combine(Environment.CurrentDirectory, ".somnia-test-data", Guid.NewGuid().ToString("N"));
        string dbPath = Path.Combine(dir, "somnia.db");
        Directory.CreateDirectory(dir);

        try
        {
            var factory = SomniaDatabase.CreateFactory(dbPath);
            SomniaDatabaseInitializer initializer = new(factory, new SomniaBackupService(dbPath));
            await initializer.InitializeAsync();

            // Eski 8 modüllü kullanıcı veritabanını simüle et: prayer silinir, diğer 8 modül 0..7 yuvalarını doldurur.
            // Simulate a pre-upgrade 8-module user DB: remove prayer and occupy slots 0..7 with the other 8 modules.
            await using (SomniaDbContext context = await factory.CreateDbContextAsync())
            {
                var prayer = await context.OrbitModules.SingleAsync(m => m.Id == "prayer");
                context.OrbitModules.Remove(prayer);

                int slot = 0;
                foreach (OrbitModuleEntity module in await context.OrbitModules
                             .Where(m => m.Id != "prayer")
                             .OrderBy(m => m.Id)
                             .ToListAsync())
                {
                    module.IsInstalled = true;
                    module.OrbitSlot = slot++;
                }

                await context.SaveChangesAsync();
            }

            // Yükseltme seed'ini yeniden çalıştır. // Run initializer again as an upgrade.
            await initializer.InitializeAsync();

            await using (SomniaDbContext verify = await factory.CreateDbContextAsync())
            {
                List<OrbitModuleEntity> modules = await verify.OrbitModules.ToListAsync();
                OrbitModuleEntity prayer = Assert.Single(modules, m => m.Id == "prayer");
                Assert.True(prayer.IsInstalled);
                Assert.Equal(8, prayer.OrbitSlot);

                // Hiçbir yuva numarası çakışmamalı. // All assigned orbit slots must be strictly unique.
                int[] slots = modules.Where(m => m.OrbitSlot.HasValue).Select(m => m.OrbitSlot!.Value).ToArray();
                Assert.Equal(9, slots.Length);
                Assert.Equal(9, slots.Distinct().Count());
            }
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
    }
}
