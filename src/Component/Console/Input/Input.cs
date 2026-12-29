using Orchestra.Component.Console.Exception;
using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Input;

public abstract class Input : IInput
{
    protected InputDefinition Definition { get; private set; }
    protected readonly Dictionary<string, object?> ParsedArguments = new(StringComparer.OrdinalIgnoreCase);
    protected readonly Dictionary<string, object?> ParsedOptions = new(StringComparer.OrdinalIgnoreCase);

    public bool IsInteractive { get; set; } = true;
    public TextReader InputStream { get; set; } = System.Console.In;

    public abstract string? FirstArgument { get; }

    protected Input(InputDefinition? definition = null)
    {
        Definition = definition ?? new InputDefinition();
    }

    public void Bind(InputDefinition definition)
    {
        ParsedArguments.Clear();
        ParsedOptions.Clear();
        Definition = definition;
        Parse();
    }

    protected abstract void Parse();

    public virtual void Validate()
    {
        var missingArguments = Definition.Arguments.Keys
            .Where(name => !ParsedArguments.ContainsKey(name) && Definition.GetArgument(name).IsRequired)
            .ToList();

        if (missingArguments.Count > 0)
            throw new MissingInputException(string.Join(", ", missingArguments));
    }

    public IReadOnlyDictionary<string, object?> Arguments
    {
        get
        {
            var result = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            foreach (var (name, arg) in Definition.Arguments)
                result[name] = ParsedArguments.TryGetValue(name, out var val) ? val : arg.DefaultValue;
            return result;
        }
    }

    public object? GetArgument(string name)
    {
        if (!Definition.HasArgument(name))
            throw new InvalidArgumentException($"The \"{name}\" argument does not exist.");

        return ParsedArguments.TryGetValue(name, out var value)
            ? value
            : Definition.GetArgument(name).DefaultValue;
    }

    public void SetArgument(string name, object? value)
    {
        if (!Definition.HasArgument(name))
            throw new InvalidArgumentException($"The \"{name}\" argument does not exist.");

        ParsedArguments[name] = value;
    }

    public bool HasArgument(string name) => Definition.HasArgument(name);

    public IReadOnlyDictionary<string, object?> Options
    {
        get
        {
            var result = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            foreach (var (name, opt) in Definition.Options)
                result[name] = ParsedOptions.TryGetValue(name, out var val) ? val : opt.DefaultValue;
            return result;
        }
    }

    public object? GetOption(string name)
    {
        if (!Definition.HasOption(name))
            throw new InvalidOptionException($"The \"--{name}\" option does not exist.");

        return ParsedOptions.TryGetValue(name, out var value)
            ? value
            : Definition.GetOption(name).DefaultValue;
    }

    public void SetOption(string name, object? value)
    {
        if (!Definition.HasOption(name))
            throw new InvalidOptionException($"The \"--{name}\" option does not exist.");

        ParsedOptions[name] = value;
    }

    public bool HasOption(string name) => Definition.HasOption(name);

    public abstract bool HasParameterOption(string[] values, bool onlyParams = false);
    public abstract string? GetParameterOption(string[] values, string? defaultValue = null, bool onlyParams = false);
}
