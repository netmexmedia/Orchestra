using Orchestra.Component.Console.Exception;

namespace Orchestra.Component.Console.Input;

public class ArrayInput : Input
{
    private readonly Dictionary<string, object?> _parameters;

    public override string? FirstArgument
    {
        get
        {
            foreach (var (key, value) in _parameters)
            {
                if (!key.StartsWith('-'))
                    return value?.ToString();
            }
            return null;
        }
    }

    public ArrayInput(IDictionary<string, object?> parameters, InputDefinition? definition = null)
        : base(definition)
    {
        _parameters = new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase);
        if (definition is not null)
            Parse();
    }

    public override bool HasParameterOption(string[] values, bool onlyParams = false)
    {
        foreach (var (k, v) in _parameters)
        {
            var key = k.All(char.IsDigit) && v is string s ? s : k;
            if (onlyParams && key == "--")
                return false;

            if (values.Contains(key))
                return true;
        }
        return false;
    }

    public override string? GetParameterOption(string[] values, string? defaultValue = null, bool onlyParams = false)
    {
        foreach (var (k, v) in _parameters)
        {
            if (onlyParams && (k == "--" || (k.All(char.IsDigit) && v?.ToString() == "--")))
                return defaultValue;

            if (values.Contains(k))
                return v?.ToString();
        }
        return defaultValue;
    }

    protected override void Parse()
    {
        foreach (var (key, value) in _parameters)
        {
            if (key.StartsWith("--", StringComparison.Ordinal))
                AddLongOption(key[2..], value);
            else if (key.StartsWith('-'))
                AddShortOption(key[1..], value);
            else
                AddArgument(key, value);
        }
    }

    private void AddShortOption(string shortcut, object? value)
    {
        if (!Definition.HasShortcut(shortcut))
            throw new InvalidOptionException($"The \"-{shortcut}\" option does not exist.");

        AddLongOption(Definition.ShortcutToName(shortcut), value);
    }

    private void AddLongOption(string name, object? value)
    {
        if (!Definition.HasOption(name))
        {
            if (!Definition.HasNegation(name))
                throw new InvalidOptionException($"The \"--{name}\" option does not exist.");

            var optName = Definition.NegationToName(name);
            if (value is not null)
                throw new InvalidOptionException($"The \"--{name}\" option does not accept a value.");

            ParsedOptions[optName] = false;
            return;
        }

        var option = Definition.GetOption(name);
        if (value is not null && !option.AcceptValue)
            throw new InvalidOptionException($"The \"--{name}\" option does not accept a value.");

        if (value is null && option.IsValueRequired)
            throw new InvalidOptionException($"The \"--{name}\" option requires a value.");

        ParsedOptions[name] = option.AcceptValue ? value ?? option.DefaultValue : true;
    }

    private void AddArgument(string name, object? value)
    {
        if (!Definition.HasArgument(name))
            throw new InvalidArgumentException($"The \"{name}\" argument does not exist.");

        ParsedArguments[name] = value;
    }
}
