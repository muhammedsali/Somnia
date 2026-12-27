using System.Globalization;
using FluentFlyoutWPF.Somnia.Contracts;

namespace FluentFlyoutWPF.Somnia.Sync;

// Somnia tekrarlama kuralları ile Google Calendar RFC 5545 RRULE dizeleri arasında çift yönlü dönüştürücü.
// Bidirectional converter between Somnia recurrence fields and Google Calendar RFC 5545 RRULE strings.
public static class RruleConverter
{
    public static IList<string>? ToGoogleRecurrence(
        RecurrenceFrequency frequency,
        int interval,
        int weekdaysMask,
        DateOnly? endDate)
    {
        if (frequency == RecurrenceFrequency.None)
        {
            return null;
        }

        List<string> parts = [];
        parts.Add(frequency == RecurrenceFrequency.Daily ? "FREQ=DAILY" : "FREQ=WEEKLY");

        if (interval > 1)
        {
            parts.Add($"INTERVAL={interval}");
        }

        if (frequency == RecurrenceFrequency.Weekly && weekdaysMask != 0)
        {
            string[] days = Enum.GetValues<DayOfWeek>()
                .Where(day => (weekdaysMask & (1 << (int)day)) != 0)
                .Select(ToRruleDay)
                .ToArray();
            if (days.Length > 0)
            {
                parts.Add($"BYDAY={string.Join(",", days)}");
            }
        }

        if (endDate is DateOnly until)
        {
            parts.Add($"UNTIL={until:yyyyMMdd}T235959Z");
        }

        return [$"RRULE:{string.Join(";", parts)}"];
    }

    public static (RecurrenceFrequency Frequency, int Interval, int WeekdaysMask, DateOnly? EndDate)
        FromGoogleRecurrence(IList<string>? recurrenceRules, DayOfWeek fallbackStartDay)
    {
        if (recurrenceRules is null || recurrenceRules.Count == 0)
        {
            return (RecurrenceFrequency.None, 1, 0, null);
        }

        string? rrule = recurrenceRules.FirstOrDefault(rule =>
            rule.StartsWith("RRULE:", StringComparison.OrdinalIgnoreCase));
        if (string.IsNullOrWhiteSpace(rrule))
        {
            return (RecurrenceFrequency.None, 1, 0, null);
        }

        Dictionary<string, string> tokens = rrule["RRULE:".Length..]
            .Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(segment => segment.Split('=', 2))
            .Where(pair => pair.Length == 2)
            .ToDictionary(pair => pair[0].Trim().ToUpperInvariant(), pair => pair[1].Trim().ToUpperInvariant());

        RecurrenceFrequency frequency = tokens.GetValueOrDefault("FREQ") switch
        {
            "DAILY" => RecurrenceFrequency.Daily,
            "WEEKLY" => RecurrenceFrequency.Weekly,
            _ => RecurrenceFrequency.None
        };

        if (frequency == RecurrenceFrequency.None)
        {
            return (RecurrenceFrequency.None, 1, 0, null);
        }

        int interval = tokens.TryGetValue("INTERVAL", out string? intervalRaw) &&
                       int.TryParse(intervalRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedInterval) &&
                       parsedInterval >= 1
            ? parsedInterval
            : 1;

        int mask = 0;
        if (frequency == RecurrenceFrequency.Weekly)
        {
            if (tokens.TryGetValue("BYDAY", out string? byDayRaw))
            {
                foreach (string code in byDayRaw.Split(',', StringSplitOptions.RemoveEmptyEntries))
                {
                    if (TryFromRruleDay(code.Trim(), out DayOfWeek day))
                    {
                        mask |= 1 << (int)day;
                    }
                }
            }

            if (mask == 0)
            {
                mask = 1 << (int)fallbackStartDay;
            }
        }

        DateOnly? endDate = null;
        if (tokens.TryGetValue("UNTIL", out string? untilRaw) && untilRaw.Length >= 8)
        {
            if (DateOnly.TryParseExact(
                    untilRaw[..8],
                    "yyyyMMdd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateOnly parsedUntil))
            {
                endDate = parsedUntil;
            }
        }

        return (frequency, interval, mask, endDate);
    }

    private static string ToRruleDay(DayOfWeek day) =>
        day switch
        {
            DayOfWeek.Monday => "MO",
            DayOfWeek.Tuesday => "TU",
            DayOfWeek.Wednesday => "WE",
            DayOfWeek.Thursday => "TH",
            DayOfWeek.Friday => "FR",
            DayOfWeek.Saturday => "SA",
            DayOfWeek.Sunday => "SU",
            _ => "MO"
        };

    private static bool TryFromRruleDay(string code, out DayOfWeek day)
    {
        (bool ok, day) = code switch
        {
            "MO" => (true, DayOfWeek.Monday),
            "TU" => (true, DayOfWeek.Tuesday),
            "WE" => (true, DayOfWeek.Wednesday),
            "TH" => (true, DayOfWeek.Thursday),
            "FR" => (true, DayOfWeek.Friday),
            "SA" => (true, DayOfWeek.Saturday),
            "SU" => (true, DayOfWeek.Sunday),
            _ => (false, DayOfWeek.Monday)
        };
        return ok;
    }
}
