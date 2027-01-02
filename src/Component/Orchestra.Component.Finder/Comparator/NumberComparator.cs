using System.Globalization;
using System.Text.RegularExpressions;

namespace Orchestra.Component.Finder.Comparator;

public sealed partial class NumberComparator : Comparator
{
    [GeneratedRegex(@"^\s*(==|!=|[<>]=?)?\s*([0-9]+(?:\.[0-9]+)?)\s*([kmgpt]i?)?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ExpressionRegex();

    public NumberComparator(string expression)
        : this(Parse(expression))
    {
    }

    private NumberComparator((double Target, string Operator) parsed)
        : base(parsed.Target, parsed.Operator)
    {
    }

    public bool Test(long value) => base.Test((double)value);

    public bool Test(int value) => base.Test((double)value);

    public bool Test(double value) => base.Test(value);

    private static (double Target, string Operator) Parse(string expression)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(expression);

        var match = ExpressionRegex().Match(expression);
        if (!match.Success)
        {
            throw new ArgumentException($"Don't understand '{expression}' as a number test.", nameof(expression));
        }

        var op = match.Groups[1].Success ? match.Groups[1].Value : "==";
        var number = double.Parse(match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture);
        var unit = match.Groups[3].Success ? match.Groups[3].Value.ToLowerInvariant() : string.Empty;

        var multiplier = unit switch
        {
            "" => 1d,
            "k" => 1_000d,
            "ki" => 1_024d,
            "m" => 1_000_000d,
            "mi" => 1_048_576d,
            "g" => 1_000_000_000d,
            "gi" => 1_073_741_824d,
            "t" => 1_000_000_000_000d,
            "ti" => 1_099_511_627_776d,
            "p" => 1_000_000_000_000_000d,
            "pi" => 1_125_899_906_842_624d,
            _ => throw new ArgumentException($"Unknown unit suffix '{unit}' in '{expression}'.", nameof(expression))
        };

        return (number * multiplier, op);
    }
}
