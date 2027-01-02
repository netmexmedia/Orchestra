using System.Reflection;
using Orchestra.Component.Console.Exception;
using Orchestra.Component.Console.Helper;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;
using Orchestra.Contracts.Console;
using Orchestra.Contracts.Console.Attribute;

namespace Orchestra.Component.Console;

public abstract class Command
{
    public const int Success = 0;
    public const int Failure = 1;
    public const int Invalid = 2;

    private readonly InputDefinition _definition = new();
    private readonly List<string> _aliases = [];
    private readonly List<string> _usages = [];
    private bool _applicationDefinitionMerged;
    private bool _applicationDefinitionMergedWithArgs;
    private bool _configured;
    private string _name = string.Empty;
    private string _description = string.Empty;
    private bool _hidden;

    public ConsoleApplication? Application { get; set; }
    public HelperSet? HelperSet { get; set; }
    public InputDefinition Definition => _definition;

    public string Name
    {
        get => _name;
        set
        {
            ValidateName(value);
            _name = value;
        }
    }

    public string Description
    {
        get => _description;
        set => _description = value;
    }

    public string Help { get; set; } = string.Empty;

    public bool Hidden
    {
        get => _hidden;
        set => _hidden = value;
    }

    public IReadOnlyList<string> Aliases => _aliases;

    protected Command(string? name = null)
    {
        if (GetType().GetCustomAttribute<AsCommandAttribute>() is { } attr)
        {
            if (!string.IsNullOrWhiteSpace(attr.Name))
                _name = attr.Name;
            if (!string.IsNullOrWhiteSpace(attr.Description))
                _description = attr.Description;
            if (attr.Aliases.Length > 0)
                SetAliases(attr.Aliases);
            _hidden = attr.Hidden;
        }

        if (!string.IsNullOrWhiteSpace(name))
            Name = name;
    }

    internal void EnsureConfigured()
    {
        if (_configured)
            return;

        _configured = true;
        Configure();
    }

    public void SetAliases(IEnumerable<string> aliases)
    {
        _aliases.Clear();
        foreach (var alias in aliases)
        {
            ValidateName(alias);
            _aliases.Add(alias);
        }
    }

    public Command AddUsage(string usage)
    {
        if (!string.IsNullOrWhiteSpace(Name) && !usage.StartsWith(Name, StringComparison.Ordinal))
            usage = $"{Name} {usage}";

        _usages.Add(usage);
        return this;
    }

    public IReadOnlyList<string> GetUsages()
    {
        var usages = new List<string> { GetSynopsis() };
        usages.AddRange(_usages);
        return usages;
    }

    public string GetSynopsis(bool shortSynopsis = false)
    {
        var synopsis = _definition.GetSynopsis(shortSynopsis);
        return string.IsNullOrEmpty(synopsis) ? Name : $"{Name} {synopsis}";
    }

    protected Command AddArgument(
        string name,
        InputArgumentMode mode = InputArgumentMode.Optional,
        string description = "",
        object? defaultValue = null,
        IReadOnlyList<string>? suggestedValues = null)
    {
        _definition.AddArgument(new InputArgument(name, mode, description, defaultValue, suggestedValues));
        return this;
    }

    protected Command AddArgument(string name, bool required, string description = "", string? defaultValue = null)
    {
        _definition.AddArgument(new InputArgument(
            name,
            required ? InputArgumentMode.Required : InputArgumentMode.Optional,
            description,
            defaultValue));
        return this;
    }

    protected Command AddOption(
        string name,
        string? shortcut = null,
        InputOptionMode mode = InputOptionMode.ValueNone,
        string description = "",
        object? defaultValue = null,
        IReadOnlyList<string>? suggestedValues = null)
    {
        _definition.AddOption(new InputOption(name, shortcut, mode, description, defaultValue, suggestedValues));
        return this;
    }

    protected Command AddOption(string name, string? shortcut, string description)
    {
        _definition.AddOption(new InputOption(name, shortcut, InputOptionMode.ValueNone, description));
        return this;
    }

    public T GetHelper<T>(string? name = null) where T : class, IHelper
    {
        if (HelperSet is null)
            throw new LogicException($"Cannot retrieve helper \"{typeof(T).Name}\" because there is no HelperSet defined.");

        return HelperSet.Get<T>(name);
    }

    public void MergeApplicationDefinition(bool mergeArgs = true)
    {
        if (Application is null)
            return;

        if (_applicationDefinitionMerged && (_applicationDefinitionMergedWithArgs || !mergeArgs))
            return;

        _definition.AddOptions(Application.Definition.Options.Values);

        if (mergeArgs)
        {
            var currentArgs = _definition.Arguments.Values.ToList();
            _definition.SetArguments(Application.Definition.Arguments.Values);
            _definition.AddArguments(currentArgs);
            _applicationDefinitionMergedWithArgs = true;
        }

        _applicationDefinitionMerged = true;
    }

    public virtual void Configure() { }

    protected virtual void Initialize(IInput input, IOutput output) { }

    protected virtual Task InteractAsync(IInput input, IOutput output, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public virtual Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
        => throw new LogicException($"You must override the ExecuteAsync() method in the concrete command class \"{GetType().Name}\".");

    public virtual Task<int> ExecuteAsync(IInput input, IOutput output, CancellationToken cancellationToken = default)
    {
        if (input is ConsoleInput consoleInput && output is ConsoleOutput consoleOutput)
            return ExecuteAsync(consoleInput, consoleOutput, cancellationToken);

        var bridgedInput = input as ConsoleInput ?? new ConsoleInput([], _definition);
        if (input is not ConsoleInput)
        {
            foreach (var (k, v) in input.Arguments)
                bridgedInput.SetArgument(k, v);
            foreach (var (k, v) in input.Options)
                bridgedInput.SetOption(k, v);
        }

        var bridgedOutput = output as ConsoleOutput ?? new ForwardingConsoleOutput(output);
        return ExecuteAsync(bridgedInput, bridgedOutput, cancellationToken);
    }

    public async Task<int> RunAsync(IInput input, IOutput output, CancellationToken cancellationToken = default)
    {
        EnsureConfigured();

        var mergeArgs = !(input is Input.Input inp && inp.HasParameterOption(["--help", "-h"], onlyParams: true));
        MergeApplicationDefinition(mergeArgs);

        if (input is Input.Input concreteInput)
            concreteInput.Bind(_definition);

        Initialize(input, output);

        if (input.IsInteractive)
            await InteractAsync(input, output, cancellationToken);

        input.Validate();

        return await ExecuteAsync(input, output, cancellationToken);
    }

    private static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Contains(' '))
            throw new InvalidCommandException($"Command name \"{name}\" is invalid.");
    }

    private sealed class ForwardingConsoleOutput(IOutput inner) : ConsoleOutput(inner.Verbosity, inner.IsDecorated, inner.Formatter)
    {
        protected override void DoWrite(string message, bool newLine)
            => inner.Write(message, newLine, Verbosity);

        public override void Write(string message, bool newLine = false, OutputVerbosity verbosity = OutputVerbosity.Normal)
            => inner.Write(message, newLine, verbosity);

        public override void WriteLine(string message = "")
            => inner.Write(message, newLine: true, OutputVerbosity.Normal);
    }
}
