using System.Globalization;
using System.Text.RegularExpressions;

namespace OneRugbyNavi2;

public static partial class ScheduleSemantics
{
    private static readonly TimeSpan JapanOffset = TimeSpan.FromHours(9);
    private static readonly CultureInfo JapaneseCulture = CultureInfo.GetCultureInfo("ja-JP");

    public static string NormalizeCategoryCode(string? category)
    {
        var value = category ?? "";
        if (string.Equals(value, "D1", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "DIV1", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "DIVISION 1", StringComparison.OrdinalIgnoreCase)) return "D1";
        if (string.Equals(value, "D2", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "DIV2", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "DIVISION 2", StringComparison.OrdinalIgnoreCase)) return "D2";
        if (string.Equals(value, "D3", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "DIV3", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "DIVISION 3", StringComparison.OrdinalIgnoreCase)) return "D3";
        if (string.Equals(value, "Replacement", StringComparison.OrdinalIgnoreCase) ||
            value.Contains("入替", StringComparison.Ordinal)) return "Replacement";
        return "Other";
    }

    [GeneratedRegex(@"(?:(?<year>20\d{2})年?)?(?<month>\d{1,2})月(?<day>\d{1,2})日", RegexOptions.CultureInvariant)]
    private static partial Regex JapaneseDateRegex();

    [GeneratedRegex(@"^\s*(?<hour>[0-9]{1,2}):(?<minute>[0-9]{2})\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex KickoffRegex();

    public static DateTime ToJapanWallTime(DateTimeOffset instant)
        => DateTime.SpecifyKind(instant.ToOffset(JapanOffset).DateTime, DateTimeKind.Unspecified);

    public static int GetCurrentSeasonStartYear(DateTimeOffset instant, int boundaryMonth = 9)
    {
        if (boundaryMonth is < 1 or > 12) throw new ArgumentOutOfRangeException(nameof(boundaryMonth));
        var japanDate = ToJapanWallTime(instant);
        return japanDate.Month >= boundaryMonth ? japanDate.Year : japanDate.Year - 1;
    }

    public static bool TryGetMatchDate(int seasonStartYear, string? dateText, out DateTime date)
    {
        date = default;
        if (seasonStartYear is < 1900 or > 2200 || string.IsNullOrWhiteSpace(dateText) ||
            dateText.Contains("or", StringComparison.OrdinalIgnoreCase) ||
            Regex.Matches(dateText, @"\d{1,2}月", RegexOptions.CultureInvariant).Count > 1)
            return false;

        var dateMatches = JapaneseDateRegex().Matches(dateText);
        if (dateMatches.Count != 1 ||
            Regex.IsMatch(dateText, @"(?:[〜～–—・,、-]\s*\d{1,2}日?|から\s*\d{1,2}日?)", RegexOptions.CultureInvariant))
            return false;

        var match = dateMatches[0];
        if (!match.Success) return false;
        if (!int.TryParse(match.Groups["month"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var month) ||
            !int.TryParse(match.Groups["day"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var day)) return false;
        var year = match.Groups["year"].Success
            ? int.Parse(match.Groups["year"].Value, CultureInfo.InvariantCulture)
            : month >= 9 ? seasonStartYear : seasonStartYear + 1;
        try
        {
            date = new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);
            return true;
        }
        catch (ArgumentOutOfRangeException) { return false; }
    }

    public static string FormatMatchDateTime(int seasonStartYear, string? dateText, string? kickoffText)
    {
        var hasDate = TryGetMatchDate(seasonStartYear, dateText, out var date);
        var dateLabel = hasDate
            ? date.ToString("yyyy/MM/dd (ddd)", JapaneseCulture)
            : string.IsNullOrWhiteSpace(dateText) ? "日付未定" : dateText.Trim();

        var time = KickoffRegex().Match(kickoffText ?? "");
        var hour = 0;
        var minute = 0;
        var hasTime = time.Success && int.TryParse(time.Groups["hour"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out hour) &&
            int.TryParse(time.Groups["minute"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out minute) && hour <= 23 && minute <= 59;
        var timeLabel = hasTime
            ? $"{hour:00}:{minute:00}"
            : string.IsNullOrWhiteSpace(kickoffText) ? "開始時刻未定" : $"開始時刻不明 ({kickoffText.Trim()})";

        return hasDate ? $"{dateLabel} {timeLabel}" : $"{dateLabel} · {timeLabel}";
    }

    public static bool TryGetMatchStart(int seasonStartYear, string? dateText, string? kickoffText, out DateTime start)
    {
        start = default;
        if (!TryGetMatchDate(seasonStartYear, dateText, out var date)) return false;
        var match = KickoffRegex().Match(kickoffText ?? "");
        if (!match.Success || !int.TryParse(match.Groups["hour"].Value, out var hour) ||
            !int.TryParse(match.Groups["minute"].Value, out var minute) || hour > 23 || minute > 59) return false;
        start = date.AddHours(hour).AddMinutes(minute);
        return true;
    }

    public static bool TryGetMatchStartJst(int seasonStartYear, string? dateText, string? kickoffText, out DateTimeOffset start)
    {
        start = default;
        if (!TryGetMatchStart(seasonStartYear, dateText, kickoffText, out var wallTime)) return false;
        start = new DateTimeOffset(DateTime.SpecifyKind(wallTime, DateTimeKind.Unspecified), JapanOffset);
        return true;
    }

    public static bool IsInProgress(string? status)
    {
        var value = status?.Trim() ?? "";
        return value.Contains("試合中", StringComparison.Ordinal) || value.Contains("開催中", StringComparison.Ordinal) ||
               value.Contains("ハーフタイム", StringComparison.Ordinal) || value.Contains("前半", StringComparison.Ordinal) ||
               value.Contains("後半", StringComparison.Ordinal) || value.Contains("延長", StringComparison.Ordinal) ||
               value.Contains("LIVE", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("IN PROGRESS", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsCancelledOrPostponed(string? status)
        => new[] { "中止", "延期", "順延", "取消" }.Any(value => (status ?? "").Contains(value, StringComparison.Ordinal));

    public static bool IsCompleted(string? status, int? homeScore, int? awayScore)
    {
        if (IsInProgress(status) || IsCancelledOrPostponed(status)) return false;
        var value = status?.Trim() ?? "";
        return (homeScore.HasValue && awayScore.HasValue) || value.Contains("試合終了", StringComparison.Ordinal) ||
               value.Contains("Full-Time", StringComparison.OrdinalIgnoreCase);
    }
}
