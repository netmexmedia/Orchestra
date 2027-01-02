using System.Globalization;
using Orchestra.Component.Scheduler.Exception;
using Orchestra.Contracts.Scheduler;

namespace Orchestra.Component.Scheduler.Trigger;

public sealed class CronExpressionTrigger : ITrigger
{
    private readonly CronField _minute;
    private readonly CronField _hour;
    private readonly CronField _dayOfMonth;
    private readonly CronField _month;
    private readonly CronField _dayOfWeek;

    public CronExpressionTrigger(string expression, TimeZoneInfo? timeZone = null)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            throw new InvalidArgumentException("Cron expression cannot be empty.");
        }

        Expression = NormalizeMacro(expression.Trim());
        TimeZone = timeZone ?? TimeZoneInfo.Utc;

        var fields = Expression.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length != 5)
        {
            throw new InvalidArgumentException($"Cron expression \"{expression}\" must contain exactly 5 fields.");
        }

        _minute = CronField.Parse(fields[0], 0, 59, null);
        _hour = CronField.Parse(fields[1], 0, 23, null);
        _dayOfMonth = CronField.Parse(fields[2], 1, 31, null);
        _month = CronField.Parse(fields[3], 1, 12, MonthNames);
        _dayOfWeek = CronField.Parse(fields[4], 0, 6, DayNames, sundayIsSeven: true);
    }

    public string Expression { get; }

    public TimeZoneInfo TimeZone { get; }

    public DateTimeOffset? GetNextRunDate(DateTimeOffset lastRun)
    {
        var local = TimeZoneInfo.ConvertTime(lastRun, TimeZone);
        var candidate = new DateTime(local.Year, local.Month, local.Day, local.Hour, local.Minute, 0, DateTimeKind.Unspecified)
            .AddMinutes(1);

        var maxIterations = 366 * 24 * 60 * 4;
        for (var i = 0; i < maxIterations; i++)
        {
            if (_month.Contains(candidate.Month) &&
                MatchesDay(candidate) &&
                _hour.Contains(candidate.Hour) &&
                _minute.Contains(candidate.Minute))
            {
                var offset = TimeZone.GetUtcOffset(candidate);
                return new DateTimeOffset(candidate, offset);
            }

            candidate = candidate.AddMinutes(1);
        }

        return null;
    }

    private bool MatchesDay(DateTime candidate)
    {
        var domMatch = _dayOfMonth.Contains(candidate.Day);
        var dowMatch = _dayOfWeek.Contains((int)candidate.DayOfWeek);

        if (_dayOfMonth.IsWildcard && _dayOfWeek.IsWildcard)
        {
            return true;
        }

        if (_dayOfMonth.IsWildcard)
        {
            return dowMatch;
        }

        if (_dayOfWeek.IsWildcard)
        {
            return domMatch;
        }

        return domMatch || dowMatch;
    }

    private static string NormalizeMacro(string expr)
        => expr.ToLowerInvariant() switch
        {
            "@yearly" or "@annually" => "0 0 1 1 *",
            "@monthly" => "0 0 1 * *",
            "@weekly" => "0 0 * * 0",
            "@daily" or "@midnight" => "0 0 * * *",
            "@hourly" => "0 * * * *",
            _ => expr
        };

    private static readonly Dictionary<string, int> MonthNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["jan"] = 1, ["feb"] = 2, ["mar"] = 3, ["apr"] = 4, ["may"] = 5, ["jun"] = 6,
        ["jul"] = 7, ["aug"] = 8, ["sep"] = 9, ["oct"] = 10, ["nov"] = 11, ["dec"] = 12
    };

    private static readonly Dictionary<string, int> DayNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["sun"] = 0, ["mon"] = 1, ["tue"] = 2, ["wed"] = 3, ["thu"] = 4, ["fri"] = 5, ["sat"] = 6
    };

    public override string ToString() => $"cron({Expression})";

    private sealed class CronField
    {
        private readonly HashSet<int> _values;

        private CronField(HashSet<int> values, bool isWildcard)
        {
            _values = values;
            IsWildcard = isWildcard;
        }

        public bool IsWildcard { get; }

        public bool Contains(int value) => _values.Contains(value);

        public static CronField Parse(
            string token,
            int min,
            int max,
            IReadOnlyDictionary<string, int>? names,
            bool sundayIsSeven = false)
        {
            var values = new HashSet<int>();
            var isWildcard = token == "*";

            foreach (var part in token.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var step = 1;
                var rangePart = part;
                var slashIdx = part.IndexOf('/');
                if (slashIdx >= 0)
                {
                    if (!int.TryParse(part[(slashIdx + 1)..], NumberStyles.Integer, CultureInfo.InvariantCulture, out step) || step <= 0)
                    {
                        throw new InvalidArgumentException($"Invalid cron step in \"{token}\".");
                    }

                    rangePart = part[..slashIdx];
                }

                int start;
                int end;

                if (rangePart == "*")
                {
                    start = min;
                    end = max;
                }
                else if (rangePart.Contains('-', StringComparison.Ordinal))
                {
                    var bounds = rangePart.Split('-', 2);
                    start = ParseValue(bounds[0], min, max, names, sundayIsSeven);
                    end = ParseValue(bounds[1], min, max, names, sundayIsSeven);
                }
                else
                {
                    start = ParseValue(rangePart, min, max, names, sundayIsSeven);
                    end = slashIdx >= 0 ? max : start;
                }

                if (start > end)
                {
                    throw new InvalidArgumentException($"Invalid cron range \"{rangePart}\" in \"{token}\".");
                }

                for (var v = start; v <= end; v += step)
                {
                    values.Add(v == 7 && sundayIsSeven ? 0 : v);
                }
            }

            return new CronField(values, isWildcard);
        }

        private static int ParseValue(
            string value,
            int min,
            int max,
            IReadOnlyDictionary<string, int>? names,
            bool sundayIsSeven)
        {
            if (names is not null && names.TryGetValue(value, out var named))
            {
                return named;
            }

            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                throw new InvalidArgumentException($"Invalid cron token \"{value}\".");
            }

            var effectiveMax = sundayIsSeven && parsed == 7 ? 7 : max;
            if (parsed < min || parsed > effectiveMax)
            {
                throw new InvalidArgumentException($"Cron value {parsed} out of range [{min}, {max}].");
            }

            return parsed;
        }
    }
}
