using System.Globalization;

namespace Orchestra.Component.HttpFoundation;

public class HeaderBag : ParameterBag
{
    private readonly Dictionary<string, List<string>> _multiValues = new(StringComparer.OrdinalIgnoreCase);

    public HeaderBag(IDictionary<string, object?>? headers = null)
    {
        if (headers is not null)
        {
            foreach (var (key, value) in headers)
                Set(key, value);
        }
    }

    public new void Set(string key, object? value) => Set(key, value, replace: true);

    public void Set(string key, object? value, bool replace)
    {
        if (value is null)
        {
            if (replace)
                Remove(key);
            return;
        }

        var values = value is IEnumerable<string> seq
            ? seq.ToList()
            : [Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty];

        if (replace || !_multiValues.TryGetValue(key, out var existing))
        {
            _multiValues[key] = values;
        }
        else
        {
            existing.AddRange(values);
        }

        base.Set(key, _multiValues[key].Count == 1
            ? _multiValues[key][0]
            : string.Join(", ", _multiValues[key]));
    }

    public void AddHeader(string key, string value) => Set(key, value, replace: false);

    public IReadOnlyList<string> GetAll(string key)
        => _multiValues.TryGetValue(key, out var values) ? values : [];

    public DateTimeOffset? GetDate(string key, DateTimeOffset? defaultValue = null)
    {
        var raw = Get<string>(key);
        if (string.IsNullOrWhiteSpace(raw))
            return defaultValue;

        return DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
            ? parsed
            : defaultValue;
    }

    public new void Remove(string key)
    {
        _multiValues.Remove(key);
        base.Remove(key);
    }

    public new void Clear()
    {
        _multiValues.Clear();
        base.Clear();
    }
}
