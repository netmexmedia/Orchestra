using System.Globalization;
using System.Text.RegularExpressions;

namespace Orchestra.Component.Finder.Comparator;

public sealed partial class DateComparator : Comparator
{
    [GeneratedRegex(@"^\s*(==|!=|[<>]=?|since|after|until|before)?\s*(.+?)\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ExpressionRegex();

    [GeneratedRegex(@"^([+-]?\d+)\s*(second|minute|hour|day|week|month|year)s?(?:\s+ago)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RelativeOffsetRegex();

    public DateComparator(string expression, DateTime? nowUtc = null)
        : this(Parse(expression, nowUtc ?? DateTime.UtcNow))
    {
    }

    private DateComparator((DateTime TargetUtc, string Operator) parsed)
        : base(parsed.TargetUtc, parsed.Operator)
    {
    }

    public bool Test(DateTime valueUtc)
    {
        var normalized = valueUtc.Kind == DateTimeKind.Utc ? valueUtc : valueUtc.ToUniversalTime();
        return base.Test(normalized);
    }

    private static (DateTime TargetUtc, string Operator) Parse(string expression, DateTime nowUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(expression);

        var match = ExpressionRegex().Match(expression);
        if (!match.Success)
        {
            throw new ArgumentException($"Don't understand '{expression}' as a date test.", nameof(expression));
        }

        var rawOp = match.Groups[1].Success ? match.Groups[1].Value.ToLowerInvariant() : "==";
        var op = rawOp switch
        {
            "since" or "after" => ">",
            "until" or "before" => "<",
            _ => rawOp
        };

        var datePart = match.Groups[2].Value.Trim();
        var target = ParseDateValue(datePart, nowUtc);
        return (target, op);
    }

    private static DateTime ParseDateValue(string value, DateTime nowUtc)
    {
        var lower = value.ToLowerInvariant();
        if (lower == "now")
        {
            return nowUtc;
        }

        if (lower == "today")
        {
            return nowUtc.Date;
        }

        if (lower == "yesterday")
        {
            return nowUtc.Date.AddDays(-1);
        }

        if (lower == "tomorrow")
        {
            return nowUtc.Date.AddDays(1);
        }

        var rel = RelativeOffsetRegex().Match(lower);
        if (rel.Success)
        {
            var amount = int.Parse(rel.Groups[1].Value, CultureInfo.InvariantCulture);
            if (lower.EndsWith("ago", StringComparison.Ordinal) && amount > 0)
            {
                amount = -amount;
            }

            return rel.Groups[2].Value switch
            {
                "second" => nowUtc.AddSeconds(amount),
                "minute" => nowUtc.AddMinutes(amount),
                "hour" => nowUtc.AddHours(amount),
                "day" => nowUtc.AddDays(amount),
                "week" => nowUtc.AddDays(amount * 7),
                "month" => nowUtc.AddMonths(amount),
                "year" => nowUtc.AddYears(amount),
                _ => throw new ArgumentException($"Unsupported relative unit in '{value}'.", nameof(value))
            };
        }

        if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var dto))
        {
            return dto.UtcDateTime;
        }

        throw new ArgumentException($"Don't understand '{value}' as a date.", nameof(value));
    }
}
