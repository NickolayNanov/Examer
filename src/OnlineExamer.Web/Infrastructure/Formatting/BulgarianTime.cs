using System.Globalization;

namespace OnlineExamer.Web.Infrastructure.Formatting;

public static class BulgarianTime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Sofia");

    /// <summary>Shows a stored UTC time as Bulgarian local time.</summary>
    public static string Format(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc, Zone).ToString("dd.MM.yyyy, HH:mm", CultureInfo.InvariantCulture);
}
