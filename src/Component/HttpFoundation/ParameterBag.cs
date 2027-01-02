using System.Globalization;
using System.Text.RegularExpressions;

namespace Orchestra.Component.HttpFoundation;

public partial class ParameterBag(IDictionary<string, object?>? parameters = null)
{
    private readonly Dictionary<string, object?> _parameters = parameters is not null
        ? new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase)
        : new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, object?> All() => _parameters;

    public IReadOnlyCollection<string> Keys() => _parameters.Keys;

    public int Count => _parameters.Count;

    public bool Has(string key) => _parameters.ContainsKey(key);

    public object? Get(string key, object? defaultValue = null)
        => _parameters.TryGetValue(key, out var value) ? value : defaultValue;

    public T? Get<T>(string key, T? defaultValue = default)
    {
        if (!_parameters.TryGetValue(key, out var value) || value is null)
            return defaultValue;

        if (value is T typed)
            return typed;

        var targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);

        try
        {
            if (targetType == typeof(bool))
            {
                if (TryParseBoolean(value, out var boolResult))
                    return (T)(object)boolResult;
                return defaultValue;
            }

            if (targetType.IsEnum)
            {
                if (value is string enumStr && Enum.TryParse(targetType, enumStr, ignoreCase: true, out var enumVal))
                    return (T)enumVal;
                return (T)Enum.ToObject(targetType, value);
            }

            if (targetType == typeof(Guid) && value is string guidStr && Guid.TryParse(guidStr, out var guidVal))
                return (T)(object)guidVal;

            if (targetType == typeof(DateTimeOffset) && value is string dtoStr &&
                DateTimeOffset.TryParse(dtoStr, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dtoVal))
                return (T)(object)dtoVal;

            return (T)Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
        }
        catch
        {
            return defaultValue;
        }
    }

    public string GetString(string key, string defaultValue = "")
        => Get<string>(key) ?? defaultValue;

    public int GetInt(string key, int defaultValue = 0)
        => Get<int>(key, defaultValue);

    public bool GetBoolean(string key, bool defaultValue = false)
        => Get<bool>(key, defaultValue);

    public string GetAlpha(string key, string defaultValue = "")
        => NonAlphaRegex().Replace(GetString(key, defaultValue), string.Empty);

    public string GetAlnum(string key, string defaultValue = "")
        => NonAlnumRegex().Replace(GetString(key, defaultValue), string.Empty);

    public string GetDigits(string key, string defaultValue = "")
        => NonDigitRegex().Replace(GetString(key, defaultValue), string.Empty);

    public void Set(string key, object? value) => _parameters[key] = value;

    public void Add(IDictionary<string, object?> parameters)
    {
        foreach (var (key, value) in parameters)
            _parameters[key] = value;
    }

    public void Replace(IDictionary<string, object?>? parameters = null)
    {
        _parameters.Clear();
        if (parameters is not null)
            Add(parameters);
    }

    public void Remove(string key) => _parameters.Remove(key);

    public void Clear() => _parameters.Clear();

    private static bool TryParseBoolean(object value, out bool result)
    {
        if (value is bool b)
        {
            result = b;
            return true;
        }

        if (value is int or long or short or byte or decimal or double or float)
        {
            result = Convert.ToDouble(value, CultureInfo.InvariantCulture) != 0;
            return true;
        }

        var str = value.ToString()?.Trim();
        if (string.IsNullOrEmpty(str))
        {
            result = false;
            return false;
        }

        switch (str.ToLowerInvariant())
        {
            case "1":
            case "true":
            case "on":
            case "yes":
                result = true;
                return true;
            case "0":
            case "false":
            case "off":
            case "no":
                result = false;
                return true;
            default:
                result = false;
                return false;
        }
    }

    [GeneratedRegex("[^a-zA-Z]")]
    private static partial Regex NonAlphaRegex();

    [GeneratedRegex("[^a-zA-Z0-9]")]
    private static partial Regex NonAlnumRegex();

    [GeneratedRegex("[^0-9]")]
    private static partial Regex NonDigitRegex();
}
