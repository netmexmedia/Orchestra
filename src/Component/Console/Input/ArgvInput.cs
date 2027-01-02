using Orchestra.Component.Console.Exception;

namespace Orchestra.Component.Console.Input;

public class ArgvInput : Input
{
    private readonly List<string> _tokens;
    private List<string> _parsed = [];

    public IReadOnlyList<string> RawTokens => _tokens;

    public override string? FirstArgument
    {
        get
        {
            var isOption = false;
            for (var i = 0; i < _tokens.Count; i++)
            {
                var token = _tokens[i];
                if (token.Length > 0 && token[0] == '-')
                {
                    if (token.Contains('=') || i + 1 >= _tokens.Count)
                        continue;

                    var nextToken = _tokens[i + 1];
                    if (nextToken.Length > 0 && nextToken[0] != '-')
                        isOption = true;

                    continue;
                }

                if (isOption)
                {
                    isOption = false;
                    continue;
                }

                return token;
            }

            return null;
        }
    }

    public ArgvInput(IEnumerable<string>? argv = null, InputDefinition? definition = null)
        : base(definition)
    {
        _tokens = argv is not null
            ? [.. argv]
            : [.. Environment.GetCommandLineArgs().Skip(1)];

        if (definition is not null)
            Parse();
    }

    public override bool HasParameterOption(string[] values, bool onlyParams = false)
    {
        foreach (var token in _tokens)
        {
            if (onlyParams && token == "--")
                return false;

            foreach (var value in values)
            {
                var leading = value.StartsWith("--", StringComparison.Ordinal) ? $"{value}=" : value;
                if (token == value || (!string.IsNullOrEmpty(leading) && token.StartsWith(leading, StringComparison.Ordinal)))
                    return true;
            }
        }

        return false;
    }

    public override string? GetParameterOption(string[] values, string? defaultValue = null, bool onlyParams = false)
    {
        var tokens = new Queue<string>(_tokens);
        while (tokens.Count > 0)
        {
            var token = tokens.Dequeue();
            if (onlyParams && token == "--")
                return defaultValue;

            foreach (var value in values)
            {
                if (token == value)
                    return tokens.Count > 0 ? tokens.Dequeue() : defaultValue;

                var leading = value.StartsWith("--", StringComparison.Ordinal) ? $"{value}=" : value;
                if (!string.IsNullOrEmpty(leading) && token.StartsWith(leading, StringComparison.Ordinal))
                    return token[leading.Length..];
            }
        }

        return defaultValue;
    }

    protected override void Parse()
    {
        var parseOptions = true;
        _parsed = [.. _tokens];

        while (_parsed.Count > 0)
        {
            var token = _parsed[0];
            _parsed.RemoveAt(0);

            if (parseOptions && token == "")
            {
                ParseArgument(token);
            }
            else if (parseOptions && token == "--")
            {
                parseOptions = false;
            }
            else if (parseOptions && token.StartsWith("--", StringComparison.Ordinal))
            {
                ParseLongOption(token);
            }
            else if (parseOptions && token.StartsWith('-') && token != "-")
            {
                ParseShortOption(token);
            }
            else
            {
                ParseArgument(token);
            }
        }
    }

    private void ParseShortOption(string token)
    {
        var name = token[1..];
        if (name.Length > 1)
        {
            var firstChar = name[0].ToString();
            if (Definition.HasShortcut(firstChar) && Definition.GetOptionForShortcut(firstChar).AcceptValue)
            {
                AddShortOption(firstChar, name[1..].TrimStart('='));
            }
            else
            {
                ParseShortOptionSet(name);
            }
        }
        else
        {
            AddShortOption(name, null);
        }
    }

    private void ParseShortOptionSet(string name)
    {
        for (var i = 0; i < name.Length; i++)
        {
            var shortcut = name[i].ToString();
            if (!Definition.HasShortcut(shortcut))
                throw new InvalidOptionException($"The \"-{shortcut}\" option does not exist.");

            var option = Definition.GetOptionForShortcut(shortcut);
            if (option.AcceptValue)
            {
                AddLongOption(option.Name, i == name.Length - 1 ? null : name[(i + 1)..]);
                break;
            }

            AddLongOption(option.Name, null);
        }
    }

    private void ParseLongOption(string token)
    {
        var name = token[2..];
        var eqPos = name.IndexOf('=');
        if (eqPos >= 0)
        {
            var value = name[(eqPos + 1)..];
            var optName = name[..eqPos];
            AddLongOption(optName, value);
        }
        else
        {
            AddLongOption(name, null);
        }
    }

    private void ParseArgument(string token)
    {
        var count = ParsedArguments.Count;

        if (Definition.HasArgument(count.ToString()))
        {
            var arg = Definition.GetArgument(count.ToString());
            ParsedArguments[arg.Name] = arg.IsArray ? new List<string> { token } : token;
        }
        else if (count < Definition.Arguments.Count)
        {
            var arg = Definition.GetArgument(count);
            ParsedArguments[arg.Name] = arg.IsArray ? new List<string> { token } : token;
        }
        else if (count > 0 && Definition.GetArgument(Definition.Arguments.Count - 1).IsArray)
        {
            var arg = Definition.GetArgument(Definition.Arguments.Count - 1);
            if (ParsedArguments[arg.Name] is List<string> list)
                list.Add(token);
        }
        else
        {
            var all = Definition.Arguments.Keys.ToList();
            var message = all.Count > 0
                ? $"Too many arguments, expected arguments \"{string.Join("\" \"", all)}\"."
                : $"No arguments expected, got \"{token}\".";
            throw new RuntimeException(message);
        }
    }

    private void AddShortOption(string shortcut, string? value)
    {
        if (!Definition.HasShortcut(shortcut))
            throw new InvalidOptionException($"The \"-{shortcut}\" option does not exist.");

        AddLongOption(Definition.ShortcutToName(shortcut), value);
    }

    private void AddLongOption(string name, string? value)
    {
        if (!Definition.HasOption(name))
        {
            if (!Definition.HasNegation(name))
                throw new InvalidOptionException($"The \"--{name}\" option does not exist.");

            var optionName = Definition.NegationToName(name);
            if (value is not null)
                throw new InvalidOptionException($"The \"--{name}\" option does not accept a value.");

            ParsedOptions[optionName] = false;
            return;
        }

        var option = Definition.GetOption(name);

        if (value is not null && !option.AcceptValue)
            throw new InvalidOptionException($"The \"--{name}\" option does not accept a value.");

        if (value is null && option.AcceptValue && _parsed.Count > 0)
        {
            var next = _parsed[0];
            if ((next.Length > 0 && next[0] != '-') || next == "")
            {
                value = next;
                _parsed.RemoveAt(0);
            }
        }

        if (value is null)
        {
            if (option.IsValueRequired)
                throw new InvalidOptionException($"The \"--{name}\" option requires a value.");

            if (!option.IsArray && !option.IsValueOptional)
                value = "true";
        }

        if (option.IsArray)
        {
            if (!ParsedOptions.TryGetValue(name, out var existing) || existing is not List<string> list)
            {
                list = [];
                ParsedOptions[name] = list;
            }
            if (value is not null)
                list.Add(value);
        }
        else if (!option.AcceptValue)
        {
            ParsedOptions[name] = true;
        }
        else
        {
            ParsedOptions[name] = value ?? option.DefaultValue;
        }
    }
}
