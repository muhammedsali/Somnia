// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Somnia.Contracts;

namespace SomniaWPF.Somnia.Services;

// Türkiye'nin 81 ili ve seçili dünya şehirleri için yerleşik koordinat ve saat dilimi kataloğu.
// Built-in coordinate and UTC offset catalog for all 81 Turkish provinces and major world cities.
public static class PrayerCityCatalog
{
    private const double TurkeyUtcOffset = 3.0;

    public static IReadOnlyList<PrayerCityInfo> Cities { get; } =
    [
        // Türkiye — 81 İl (Alfabetik sırada, UTC+3). // Turkey — All 81 provinces (alphabetical, UTC+3).
        new("adana", "Adana", 37.0000, 35.3213, TurkeyUtcOffset),
        new("adiyaman", "Adıyaman", 37.7648, 38.2786, TurkeyUtcOffset),
        new("afyonkarahisar", "Afyonkarahisar", 38.7507, 30.5567, TurkeyUtcOffset),
        new("agri", "Ağrı", 39.7191, 43.0503, TurkeyUtcOffset),
        new("aksaray", "Aksaray", 38.3687, 34.0370, TurkeyUtcOffset),
        new("amasya", "Amasya", 40.6499, 35.8353, TurkeyUtcOffset),
        new("ankara", "Ankara", 39.9334, 32.8597, TurkeyUtcOffset),
        new("antalya", "Antalya", 36.8969, 30.7133, TurkeyUtcOffset),
        new("ardahan", "Ardahan", 41.1105, 42.7022, TurkeyUtcOffset),
        new("artvin", "Artvin", 41.1828, 41.8183, TurkeyUtcOffset),
        new("aydin", "Aydın", 37.8560, 27.8416, TurkeyUtcOffset),
        new("balikesir", "Balıkesir", 39.6484, 27.8826, TurkeyUtcOffset),
        new("bartin", "Bartın", 41.6344, 32.3375, TurkeyUtcOffset),
        new("batman", "Batman", 37.8812, 41.1351, TurkeyUtcOffset),
        new("bayburt", "Bayburt", 40.2552, 40.2249, TurkeyUtcOffset),
        new("bilecik", "Bilecik", 40.1451, 29.9799, TurkeyUtcOffset),
        new("bingol", "Bingöl", 38.8855, 40.4966, TurkeyUtcOffset),
        new("bitlis", "Bitlis", 38.4006, 42.1095, TurkeyUtcOffset),
        new("bolu", "Bolu", 40.7350, 31.6061, TurkeyUtcOffset),
        new("burdur", "Burdur", 37.7204, 30.2908, TurkeyUtcOffset),
        new("bursa", "Bursa", 40.1885, 29.0610, TurkeyUtcOffset),
        new("canakkale", "Çanakkale", 40.1553, 26.4142, TurkeyUtcOffset),
        new("cankiri", "Çankırı", 40.6013, 33.6134, TurkeyUtcOffset),
        new("corum", "Çorum", 40.5506, 34.9556, TurkeyUtcOffset),
        new("denizli", "Denizli", 37.7765, 29.0864, TurkeyUtcOffset),
        new("diyarbakir", "Diyarbakır", 37.9144, 40.2306, TurkeyUtcOffset),
        new("duzce", "Düzce", 40.8438, 31.1565, TurkeyUtcOffset),
        new("edirne", "Edirne", 41.6818, 26.5623, TurkeyUtcOffset),
        new("elazig", "Elazığ", 38.6810, 39.2264, TurkeyUtcOffset),
        new("erzincan", "Erzincan", 39.7500, 39.5000, TurkeyUtcOffset),
        new("erzurum", "Erzurum", 39.9043, 41.2679, TurkeyUtcOffset),
        new("eskisehir", "Eskişehir", 39.7767, 30.5206, TurkeyUtcOffset),
        new("gaziantep", "Gaziantep", 37.0662, 37.3833, TurkeyUtcOffset),
        new("giresun", "Giresun", 40.9128, 38.3895, TurkeyUtcOffset),
        new("gumushane", "Gümüşhane", 40.4603, 39.4814, TurkeyUtcOffset),
        new("hakkari", "Hakkâri", 37.5833, 43.7333, TurkeyUtcOffset),
        new("hatay", "Hatay", 36.2023, 36.1613, TurkeyUtcOffset),
        new("igdir", "Iğdır", 39.9167, 44.0333, TurkeyUtcOffset),
        new("isparta", "Isparta", 37.7648, 30.5566, TurkeyUtcOffset),
        new("istanbul", "İstanbul", 41.0082, 28.9784, TurkeyUtcOffset),
        new("izmir", "İzmir", 38.4237, 27.1428, TurkeyUtcOffset),
        new("kahramanmaras", "Kahramanmaraş", 37.5858, 36.9371, TurkeyUtcOffset),
        new("karabuk", "Karabük", 41.2061, 32.6204, TurkeyUtcOffset),
        new("karaman", "Karaman", 37.1759, 33.2287, TurkeyUtcOffset),
        new("kars", "Kars", 40.6013, 43.0975, TurkeyUtcOffset),
        new("kastamonu", "Kastamonu", 41.3887, 33.7827, TurkeyUtcOffset),
        new("kayseri", "Kayseri", 38.7312, 35.4787, TurkeyUtcOffset),
        new("kilis", "Kilis", 36.7184, 37.1212, TurkeyUtcOffset),
        new("kirikkale", "Kırıkkale", 39.8468, 33.5153, TurkeyUtcOffset),
        new("kirklareli", "Kırklareli", 41.7333, 27.2167, TurkeyUtcOffset),
        new("kirsehir", "Kırşehir", 39.1425, 34.1709, TurkeyUtcOffset),
        new("kocaeli", "Kocaeli", 40.7654, 29.9408, TurkeyUtcOffset),
        new("konya", "Konya", 37.8746, 32.4932, TurkeyUtcOffset),
        new("kutahya", "Kütahya", 39.4167, 29.9833, TurkeyUtcOffset),
        new("malatya", "Malatya", 38.3552, 38.3095, TurkeyUtcOffset),
        new("manisa", "Manisa", 38.6191, 27.4289, TurkeyUtcOffset),
        new("mardin", "Mardin", 37.3212, 40.7245, TurkeyUtcOffset),
        new("mersin", "Mersin", 36.8121, 34.6415, TurkeyUtcOffset),
        new("mugla", "Muğla", 37.2153, 28.3636, TurkeyUtcOffset),
        new("mus", "Muş", 38.7432, 41.5064, TurkeyUtcOffset),
        new("nevsehir", "Nevşehir", 38.6244, 34.7239, TurkeyUtcOffset),
        new("nigde", "Niğde", 37.9667, 34.6833, TurkeyUtcOffset),
        new("ordu", "Ordu", 40.9839, 37.8764, TurkeyUtcOffset),
        new("osmaniye", "Osmaniye", 37.0742, 36.2478, TurkeyUtcOffset),
        new("rize", "Rize", 41.0201, 40.5234, TurkeyUtcOffset),
        new("sakarya", "Sakarya", 40.7569, 30.3783, TurkeyUtcOffset),
        new("samsun", "Samsun", 41.2867, 36.3300, TurkeyUtcOffset),
        new("sanliurfa", "Şanlıurfa", 37.1591, 38.7969, TurkeyUtcOffset),
        new("siirt", "Siirt", 37.9333, 41.9500, TurkeyUtcOffset),
        new("sinop", "Sinop", 42.0231, 35.1531, TurkeyUtcOffset),
        new("sirnak", "Şırnak", 37.5164, 42.4611, TurkeyUtcOffset),
        new("sivas", "Sivas", 39.7477, 37.0179, TurkeyUtcOffset),
        new("tekirdag", "Tekirdağ", 40.9833, 27.5167, TurkeyUtcOffset),
        new("tokat", "Tokat", 40.3167, 36.5500, TurkeyUtcOffset),
        new("trabzon", "Trabzon", 41.0015, 39.7178, TurkeyUtcOffset),
        new("tunceli", "Tunceli", 39.1079, 39.5401, TurkeyUtcOffset),
        new("usak", "Uşak", 38.6823, 29.4082, TurkeyUtcOffset),
        new("van", "Van", 38.4891, 43.4089, TurkeyUtcOffset),
        new("yalova", "Yalova", 40.6500, 29.2667, TurkeyUtcOffset),
        new("yozgat", "Yozgat", 39.8181, 34.8147, TurkeyUtcOffset),
        new("zonguldak", "Zonguldak", 41.4564, 31.7987, TurkeyUtcOffset),

        // Seçili Uluslararası Şehirler. // Selected International Cities.
        new("mekke", "Mekke", 21.4225, 39.8262, 3.0, "Suudi Arabistan"),
        new("medine", "Medine", 24.4672, 39.6112, 3.0, "Suudi Arabistan"),
        new("kudus", "Kudüs", 31.7683, 35.2137, 2.0, "Filistin"),
        new("lefkosa", "Lefkoşa", 35.1856, 33.3823, 2.0, "KKTC"),
        new("baku", "Bakü", 40.4093, 49.8671, 4.0, "Azerbaycan"),
        new("berlin", "Berlin", 52.5200, 13.4050, 1.0, "Almanya"),
        new("londra", "Londra", 51.5072, -0.1276, 0.0, "Birleşik Krallık")
    ];

    private static readonly Dictionary<string, PrayerCityInfo> CityMap =
        Cities.ToDictionary(city => city.Key, StringComparer.OrdinalIgnoreCase);

    public static PrayerCityInfo DefaultCity => CityMap["istanbul"];

    public static PrayerCityInfo Resolve(string? cityKey) =>
        !string.IsNullOrWhiteSpace(cityKey) && CityMap.TryGetValue(cityKey.Trim(), out PrayerCityInfo? city)
            ? city
            : DefaultCity;
}
