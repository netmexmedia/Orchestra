using System.Globalization;
using System.Text;
using Orchestra.Contracts.ExpressionLanguage;

namespace Orchestra.Component.ExpressionLanguage;

public sealed class Compiler
{
    private readonly StringBuilder _source = new();

    public IReadOnlyDictionary<string, ExpressionFunction> Functions { get; }

    public Compiler(IReadOnlyDictionary<string, ExpressionFunction>? functions = null)
    {
        Functions = functions ?? new Dictionary<string, ExpressionFunction>(StringComparer.OrdinalIgnoreCase);
    }

    public string GetSource() => _source.ToString();

    public Compiler Reset()
    {
        _source.Clear();
        return this;
    }

    public Compiler Compile(Node.Node node)
    {
        node.Compile(this);
        return this;
    }

    public Compiler Raw(string value)
    {
        _source.Append(value);
        return this;
    }

    public Compiler String(string value)
    {
        var escaped = value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal)
            .Replace("\r", "\\r", StringComparison.Ordinal)
            .Replace("\t", "\\t", StringComparison.Ordinal);
        _source.Append('"').Append(escaped).Append('"');
        return this;
    }

    public Compiler Repr(object? value)
    {
        switch (value)
        {
            case null:
                return Raw("null");
            case bool b:
                return Raw(b ? "true" : "false");
            case string s:
                return String(s);
            case int or long or short or byte or sbyte or uint or ulong or ushort:
                return Raw(Convert.ToString(value, CultureInfo.InvariantCulture) ?? "0");
            case decimal d:
                return Raw(d == Math.Truncate(d)
                    ? ((long)d).ToString(CultureInfo.InvariantCulture)
                    : d.ToString(CultureInfo.InvariantCulture) + "m");
            case double or float:
                return Raw(Convert.ToString(value, CultureInfo.InvariantCulture) ?? "0");
            default:
                return String(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty);
        }
    }
}
