using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;

namespace Orchestra.Component.Console;

public abstract class Command
{
    public const int Success = 0;
    public const int Failure = 1;
    public const int Invalid = 2;

    private readonly List<ArgumentDefinition> _arguments = [];
    private readonly List<OptionDefinition> _options = [];

    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    internal IReadOnlyList<ArgumentDefinition> ArgumentDefinitions => _arguments;
    internal IReadOnlyList<OptionDefinition> OptionDefinitions => _options;

    protected Command AddArgument(string name, bool required = false, string description = "", string? defaultValue = null)
    {
        _arguments.Add(new ArgumentDefinition(name, required, description, defaultValue));
        return this;
    }

    protected Command AddOption(string name, string? shortcut = null, string description = "")
    {
        _options.Add(new OptionDefinition(name, shortcut, description));
        return this;
    }

    public virtual void Configure() { }

    public abstract Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default);
}