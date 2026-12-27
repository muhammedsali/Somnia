using FluentFlyoutWPF.Somnia.Services;
using Xunit;

namespace FluentFlyout.Tests.Somnia;

// SomniaFormatters Türkçe para birimi, tarih ve Jarvis selamlama biçimlendirme testleri.
// Tests for SomniaFormatters Turkish currency, date, and Jarvis greeting formatting.
public sealed class SomniaFormattersTests
{
    [Fact]
    public void FormatCurrency_AlwaysUsesTurkishLiraWithoutDollarSign()
    {
        string positive = SomniaFormatters.FormatCurrency(1250.5m);
        string compact = SomniaFormatters.FormatCurrency(1250m, compact: true);
        string negative = SomniaFormatters.FormatCurrency(-450m, compact: true);

        Assert.StartsWith("₺", positive, StringComparison.Ordinal);
        Assert.DoesNotContain("$", positive, StringComparison.Ordinal);
        Assert.Equal("₺1.250,50", positive);
        Assert.Equal("₺1.250", compact);
        Assert.Equal("-₺450", negative);
    }

    [Fact]
    public void FormatShortAndNumericDate_UseTurkishFormat()
    {
        DateOnly date = new(2026, 12, 27);

        Assert.Equal("27 Ara 2026", SomniaFormatters.FormatShortDate(date));
        Assert.Equal("27.12.2026", SomniaFormatters.FormatNumericDate(date));
        Assert.Equal("Aralık 2026", SomniaFormatters.FormatMonthYear(2026, 12));
    }

    [Theory]
    [InlineData(6, "Günaydın, Muhammed")]
    [InlineData(14, "İyi günler, Muhammed")]
    [InlineData(19, "İyi akşamlar, Muhammed")]
    [InlineData(23, "İyi geceler, Muhammed")]
    [InlineData(2, "İyi geceler, Muhammed")]
    public void BuildGreeting_ReturnsDynamicTimeOfDayGreeting(int hour, string expected)
    {
        DateTime time = new(2026, 12, 27, hour, 30, 0);

        Assert.Equal(expected, SomniaFormatters.BuildGreeting(time));
    }

    [Fact]
    public void BuildDailyBriefing_ProducesLiveTurkishSummaryFromDatabaseMetrics()
    {
        DateTime sunday = new(2026, 12, 27, 15, 0, 0);

        string briefing = SomniaFormatters.BuildDailyBriefing(
            sunday,
            pendingTasks: 3,
            todayEvents: 2,
            waterIntakeMl: 1000,
            waterTargetMl: 2500);

        Assert.Contains("27 Aralık Pazar", briefing, StringComparison.Ordinal);
        Assert.Contains("3 görevin", briefing, StringComparison.Ordinal);
        Assert.Contains("2 etkinliğin", briefing, StringComparison.Ordinal);
        Assert.Contains("%60", briefing, StringComparison.Ordinal);
    }
}
