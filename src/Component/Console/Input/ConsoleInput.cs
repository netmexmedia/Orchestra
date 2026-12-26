using Orchestra.Component.Console.Exception;

namespace Orchestra.Component.Console.Input;

public class ConsoleInput
{
    private readonly Dictionary<string, string?> _namedArguments = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _flags = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _positionalArgs = [];

    public IReadOnlyList<string> RawArguments { get; }

    public ConsoleInput(string[] args, IReadOnlyList<ArgumentDefinition>? definitions = null, IReadOnlyList<OptionDefinition>? optionDefs = null)
    {
        RawArguments = args;

        foreach (var arg in args)
        {
            if (arg.StartsWith(ConsoleConstants.LongOptionPrefix, StringComparison.Ordinal))
            {
                _flags.Add(arg[ConsoleConstants.LongOptionPrefix.Length..]);
            }
            else if (arg.StartsWith(ConsoleConstants.ShortOptionPrefix) && arg.Length == 2)
            {
                var shortFlag = arg[1..];
                _flags.Add(shortFlag);
                var matchedOpt = optionDefs?.FirstOrDefault(o => string.Equals(o.Shortcut, shortFlag, StringComparison.Ordinal));
                if (matchedOpt is not null)
                    _flags.Add(matchedOpt.Name);
            }
            else
            {
                _positionalArgs.Add(arg);
            }
        }

        if (definitions is not null)
        {
            for (var i = 0; i < definitions.Count; i++)
            {
                var def = definitions[i];
                var val = i < _positionalArgs.Count ? _positionalArgs[i] : def.DefaultValue;
                if (def.Required && string.IsNullOrWhiteSpace(val))
                    throw new MissingInputException(def.Name);

                _namedArguments[def.Name] = val;
            }
        }
    }

    public string? GetArgument(string name, string? defaultValue = null)
        => _namedArguments.TryGetValue(name, out var val) && val is not null ? val : defaultValue;

    public string? GetArgument(int index, string? defaultValue = null)
        => index >= 0 && index < _positionalArgs.Count ? _positionalArgs[index] : defaultValue;

    public bool GetOption(string name) => _flags.Contains(name);

    public bool HasOption(string optionName) => _flags.Contains(optionName);
}
