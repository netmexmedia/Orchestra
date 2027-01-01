using System.Globalization;
using Orchestra.Component.Scheduler.Exception;
using Orchestra.Contracts.Scheduler;

namespace Orchestra.Component.Scheduler.Trigger;

public sealed class PeriodicalTrigger : ITrigger
{
    public PeriodicalTrigger(
        TimeSpan interval,
        DateTimeOffset? from = null,
        DateTimeOffset? until = null)
    {
        if (interval <= TimeSpan.Zero)
        {
            throw new InvalidArgumentException("Interval must be greater than zero.");
        }

        if (from.HasValue && until.HasValue && from.Value > until.Value)
        {
            throw new InvalidArgumentException("Start date cannot be after end date.");
        }

        Interval = interval;
        From = from;
        Until = until;
    }

    public TimeSpan Interval { get; }

    public DateTimeOffset? From { get; }

    public DateTimeOffset? Until { get; }

    public DateTimeOffset? GetNextRunDate(DateTimeOffset lastRun)
    {
        var candidate = lastRun.Add(Interval);

        if (From.HasValue && candidate < From.Value)
        {
            candidate = From.Value;
        }

        if (Until.HasValue && candidate > Until.Value)
        {
            return null;
        }

        return candidate;
    }

    public static PeriodicalTrigger Parse(string intervalSpec, DateTimeOffset? from = null, DateTimeOffset? until = null)
    {
        if (string.IsNullOrWhiteSpace(intervalSpec))
        {
            throw new InvalidArgumentException("Interval specification cannot be empty.");
        }

        var trimmed = intervalSpec.Trim().ToLowerInvariant();
        if (TimeSpan.TryParse(trimmed, CultureInfo.InvariantCulture, out var exact))
        {
            return new PeriodicalTrigger(exact, from, until);
        }

        var parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 2 && double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var amount))
        {
            var unit = parts[1].TrimEnd('s');
            var span = unit switch
            {
                "second" or "sec" => TimeSpan.FromSeconds(amount),
                "minute" or "min" => TimeSpan.FromMinutes(amount),
                "hour" or "hr" => TimeSpan.FromHours(amount),
                "day" => TimeSpan.FromDays(amount),
                "week" => TimeSpan.FromDays(amount * 7),
                _ => throw new InvalidArgumentException($"Unsupported interval unit \"{parts[1]}\".")
            };

            return new PeriodicalTrigger(span, from, until);
        }

        throw new InvalidArgumentException($"Unable to parse interval \"{intervalSpec}\".");
    }

    public override string ToString()
        => $"every {Interval.TotalSeconds.ToString("0.##", CultureInfo.InvariantCulture)}s";
}
