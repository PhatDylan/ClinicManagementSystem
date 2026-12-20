using System.Globalization;
using Microsoft.AspNetCore.WebUtilities;

namespace Hospital.BlazorServer.Models;

public sealed record AdminDashboardRange(DateTime From, DateTime To, string Period)
{
    public const string TodayPeriod = "today";

    public const string SevenDaysPeriod = "7days";

    public const string MonthPeriod = "month";

    public const string CustomPeriod = "custom";

    public static DateTime Today =>
        DateTimeOffset.UtcNow
            .ToOffset(TimeSpan.FromHours(7))
            .Date;

    // ==================== PRESET ====================

    public static AdminDashboardRange Preset(string period)
    {
        var today = Today;

        return period switch
        {
            TodayPeriod => new(
                today,
                today,
                TodayPeriod),

            MonthPeriod => new(
                new DateTime(today.Year, today.Month, 1),
                today,
                MonthPeriod),

            _ => new(
                today.AddDays(-6),
                today,
                SevenDaysPeriod)
        };
    }

    // ==================== VALIDATE ====================

    public static bool IsValid(
        DateTime from,
        DateTime to)
    {
        from = from.Date;
        to = to.Date;

        return from <= to &&

               from > DateTime.MinValue.Date &&

               to < DateTime.MaxValue.Date &&

               (to - from).TotalDays <= 365;
    }

    // ==================== PARSE QUERY ====================

    public static AdminDashboardRange FromQuery(
        string? from,
        string? to,
        string? period)
    {
        if (!DateTime.TryParseExact(
                from,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var start) ||

            !DateTime.TryParseExact(
                to,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var end) ||

            !IsValid(start, end))
        {
            return Preset(
                period ?? SevenDaysPeriod);
        }

        var selectedPeriod =
            period is TodayPeriod
                or SevenDaysPeriod
                or MonthPeriod
                or CustomPeriod

                ? period

                : CustomPeriod;

        return new AdminDashboardRange(
            start.Date,
            end.Date,
            selectedPeriod);
    }

    // ==================== READ FROM URL ====================

    public static AdminDashboardRange FromUri(string uri)
    {
        var query = QueryHelpers.ParseQuery(
            new Uri(uri).Query);

        string? Read(string key)
        {
            return query.TryGetValue(key, out var value)
                ? value.ToString()
                : null;
        }

        return FromQuery(
            Read("from"),
            Read("to"),
            Read("period"));
    }
}