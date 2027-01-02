using System.Reflection;
using Orchestra.Component.Console.Commands;
using Orchestra.Component.Console.Event;
using Orchestra.Component.Console.Exception;
using Orchestra.Component.Console.Helper;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;
using Orchestra.Contracts.Console;
using Orchestra.Contracts.Console.Attribute;
using Orchestra.Contracts.EventDispatcher;

namespace Orchestra.Component.Console;

public class ConsoleApplication
{
    private readonly Dictionary<string, Command> _commands = new(StringComparer.OrdinalIgnoreCase);
    private bool _initialized;

    public string Name { get; set; }
    public string Version { get; set; }
    public InputDefinition Definition { get; }
    public HelperSet HelperSet { get; set; }
    public ICommandLoader? CommandLoader { get; set; }
    public IEventDispatcher? EventDispatcher { get; set; }
    public bool CatchExceptions { get; set; } = true;
    public bool AutoExit { get; set; }
    public string DefaultCommand { get; set; } = ConsoleConstants.ListCommand;
    public bool SingleCommand { get; private set; }

    public IReadOnlyDictionary<string, Command> Commands
    {
        get
        {
            Init();
            return _commands;
        }
    }

    public ConsoleApplication(
        string appName = ConsoleConstants.DefaultAppName,
        string version = ConsoleConstants.DefaultVersion)
    {
        Name = appName;
        Version = version;
        Definition = GetDefaultInputDefinition();
        HelperSet = GetDefaultHelperSet();
    }

    public void SetDefaultCommand(string commandName, bool isSingleCommand = false)
    {
        DefaultCommand = commandName;
        if (isSingleCommand)
        {
            Find(commandName);
            SingleCommand = true;
        }
    }

    public Command? Add(Command command)
    {
        ArgumentNullException.ThrowIfNull(command);
        Init();

        command.Application = this;
        command.HelperSet ??= HelperSet;

        if (string.IsNullOrWhiteSpace(command.Name) &&
            command.GetType().GetCustomAttribute<AsCommandAttribute>() is { } attr)
        {
            if (!string.IsNullOrWhiteSpace(attr.Name))
                command.Name = attr.Name;
            if (string.IsNullOrWhiteSpace(command.Description))
                command.Description = attr.Description;
            if (attr.Aliases.Length > 0 && command.Aliases.Count == 0)
                command.SetAliases(attr.Aliases);
            if (attr.Hidden)
                command.Hidden = true;
        }

        if (string.IsNullOrWhiteSpace(command.Name))
            throw new InvalidCommandException($"Command \"{command.GetType().Name}\" must have a non-empty Name.");

        command.EnsureConfigured();

        _commands[command.Name] = command;
        foreach (var alias in command.Aliases)
            _commands[alias] = command;

        return command;
    }

    public void AddCommands(IEnumerable<Command> commands)
    {
        foreach (var command in commands)
            Add(command);
    }

    public bool Has(string name)
    {
        Init();
        return _commands.ContainsKey(name) || (CommandLoader?.Has(name) ?? false);
    }

    public Command Get(string name)
    {
        Init();

        if (!_commands.TryGetValue(name, out var command))
        {
            if (CommandLoader is not null && CommandLoader.Has(name))
            {
                if (CommandLoader.Get(name) is Command loaded)
                {
                    Add(loaded);
                    command = _commands[name];
                }
            }

            if (command is null)
                throw new CommandNotFoundException(name);
        }

        return command;
    }

    public Command Find(string name)
    {
        Init();

        var allNames = _commands.Keys.ToList();
        if (CommandLoader is not null)
            allNames.AddRange(CommandLoader.GetNames());

        var distinctNames = allNames.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var exact = distinctNames.FirstOrDefault(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
            return Get(exact);

        var prefixMatches = distinctNames
            .Where(n => n.StartsWith(name, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (prefixMatches.Count == 1)
            return Get(prefixMatches[0]);

        var alternatives = FindAlternatives(name, distinctNames);
        if (prefixMatches.Count > 1)
            alternatives = [.. prefixMatches.Concat(alternatives).Distinct(StringComparer.OrdinalIgnoreCase)];

        throw new CommandNotFoundException(name, alternatives);
    }

    public IReadOnlyDictionary<string, Command> All(string? namespaceFilter = null)
    {
        Init();

        if (CommandLoader is not null)
        {
            foreach (var name in CommandLoader.GetNames())
            {
                if (!_commands.ContainsKey(name) && CommandLoader.Get(name) is Command cmd)
                    Add(cmd);
            }
        }

        if (string.IsNullOrWhiteSpace(namespaceFilter))
            return _commands;

        var prefix = namespaceFilter.TrimEnd(':') + ":";
        return _commands
            .Where(kv => kv.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);
    }

    public Task<int> RunAsync(string[] args, CancellationToken cancellationToken = default)
        => RunAsync(new ArgvInput(args), new ConsoleOutput(), cancellationToken);

    public Task<int> RunAsync(string[] args, ConsoleOutput output, CancellationToken cancellationToken = default)
        => RunAsync(new ConsoleInput(args), output, cancellationToken);

    public async Task<int> RunAsync(IInput? input = null, IOutput? output = null, CancellationToken cancellationToken = default)
    {
        input ??= new ArgvInput();
        output ??= new ConsoleOutput();

        ConfigureIO(input, output);

        int exitCode;
        try
        {
            exitCode = await DoRunAsync(input, output, cancellationToken);
        }
        catch (System.Exception ex)
        {
            if (!CatchExceptions)
                throw;

            exitCode = RenderThrowable(ex, output);
        }

        if (AutoExit)
            Environment.Exit(exitCode);

        return exitCode;
    }

    protected virtual async Task<int> DoRunAsync(IInput input, IOutput output, CancellationToken cancellationToken)
    {
        if (input.HasParameterOption([ConsoleConstants.VersionLongOption, ConsoleConstants.VersionShortOption], onlyParams: true))
        {
            output.WriteLine($"{Name} <info>{Version}</info>");
            return Command.Success;
        }

        var name = GetCommandName(input);
        var wantsHelp = input.HasParameterOption([ConsoleConstants.HelpLongOption, ConsoleConstants.HelpShortOption], onlyParams: true);

        if (string.IsNullOrWhiteSpace(name))
        {
            name = DefaultCommand;
            if (!SingleCommand)
            {
                var rawArgs = input is ArgvInput argv ? argv.RawTokens.ToList() : [];
                rawArgs.Insert(0, DefaultCommand);
                input = input is ConsoleInput ? new ConsoleInput([.. rawArgs]) : new ArgvInput(rawArgs);
                ConfigureIO(input, output);
            }
        }

        Command command;
        try
        {
            command = Find(name);
        }
        catch (System.Exception ex)
        {
            if (EventDispatcher is not null)
            {
                var errorEvent = new ConsoleErrorEvent(input, output, ex);
                await EventDispatcher.DispatchAsync(errorEvent, cancellationToken);
                ex = errorEvent.Error;
            }

            if (output is ConsoleOutput co)
            {
                co.Error(ex.Message);
                new DescriptorHelper().Describe(output, this);
                return Command.Failure;
            }

            throw;
        }

        if (wantsHelp)
        {
            var helpCommand = (HelpCommand)Get(ConsoleConstants.HelpCommand);
            helpCommand.TargetCommand = command;
            command = helpCommand;
        }

        return await DoRunCommandAsync(command, input, output, cancellationToken);
    }

    protected virtual async Task<int> DoRunCommandAsync(Command command, IInput input, IOutput output, CancellationToken cancellationToken)
    {
        if (EventDispatcher is null)
            return await command.RunAsync(input, output, cancellationToken);

        var commandEvent = new ConsoleCommandEvent(command, input, output);
        await EventDispatcher.DispatchAsync(commandEvent, cancellationToken);

        int exitCode;
        try
        {
            exitCode = commandEvent.CommandShouldRun
                ? await command.RunAsync(input, output, cancellationToken)
                : ConsoleCommandEvent.ReturnCodeDisabled;
        }
        catch (System.Exception ex)
        {
            var errorEvent = new ConsoleErrorEvent(input, output, ex, command);
            await EventDispatcher.DispatchAsync(errorEvent, cancellationToken);
            ex = errorEvent.Error;
            exitCode = errorEvent.ExitCode;

            var terminateAfterError = new ConsoleTerminateEvent(command, input, output, exitCode);
            await EventDispatcher.DispatchAsync(terminateAfterError, cancellationToken);
            throw ex;
        }

        var terminateEvent = new ConsoleTerminateEvent(command, input, output, exitCode);
        await EventDispatcher.DispatchAsync(terminateEvent, cancellationToken);
        return terminateEvent.ExitCode;
    }


    protected virtual void ConfigureIO(IInput input, IOutput output)
    {
        if (input.HasParameterOption([ConsoleConstants.AnsiLongOption], onlyParams: true))
            output.IsDecorated = true;
        else if (input.HasParameterOption([ConsoleConstants.NoAnsiLongOption], onlyParams: true))
            output.IsDecorated = false;

        if (input.HasParameterOption([ConsoleConstants.NoInteractionLongOption, ConsoleConstants.NoInteractionShortOption], onlyParams: true))
            input.IsInteractive = false;

        if (input.HasParameterOption([ConsoleConstants.QuietLongOption, ConsoleConstants.QuietShortOption], onlyParams: true))
        {
            output.Verbosity = OutputVerbosity.Quiet;
            input.IsInteractive = false;
        }
        else if (input.HasParameterOption(["-vvv", "--verbose=3"], onlyParams: true))
        {
            output.Verbosity = OutputVerbosity.Debug;
        }
        else if (input.HasParameterOption(["-vv", "--verbose=2"], onlyParams: true))
        {
            output.Verbosity = OutputVerbosity.VeryVerbose;
        }
        else if (input.HasParameterOption([ConsoleConstants.VerboseLongOption, ConsoleConstants.VerboseShortOption, "--verbose=1"], onlyParams: true))
        {
            output.Verbosity = OutputVerbosity.Verbose;
        }
    }

    protected virtual string? GetCommandName(IInput input)
        => SingleCommand ? DefaultCommand : input.FirstArgument;

    protected virtual InputDefinition GetDefaultInputDefinition() => new(
        [
            new InputArgument("command", InputArgumentMode.Required, "The command to execute")
        ],
        [
            new InputOption("help", "h", InputOptionMode.ValueNone, "Display help for the given command"),
            new InputOption("quiet", "q", InputOptionMode.ValueNone, "Do not output any message"),
            new InputOption("verbose", "v|vv|vvv", InputOptionMode.ValueNone, "Increase the verbosity of messages: 1 for normal output, 2 for more verbose output and 3 for debug"),
            new InputOption("version", "V", InputOptionMode.ValueNone, "Display this application version"),
            new InputOption("ansi", null, InputOptionMode.ValueNegatable, "Force (or disable --no-ansi) ANSI output"),
            new InputOption("no-interaction", "n", InputOptionMode.ValueNone, "Do not ask any interactive question")
        ]);

    protected virtual HelperSet GetDefaultHelperSet() => new(
        [
            new QuestionHelper(),
            new DescriptorHelper()
        ]);

    protected virtual IEnumerable<Command> GetDefaultCommands() =>
        [
            new HelpCommand(),
            new ListCommand()
        ];

    private int RenderThrowable(System.Exception ex, IOutput output)
    {
        if (output is ConsoleOutput co)
            co.Error(ex.Message);
        else
            output.WriteLine($"<error>{ConsoleConstants.ErrorPrefix}{ex.Message}</error>");

        return ex.HResult is > 0 and <= 255 ? ex.HResult : Command.Failure;
    }

    private void Init()
    {
        if (_initialized)
            return;

        _initialized = true;
        foreach (var command in GetDefaultCommands())
            Add(command);
    }

    private static List<string> FindAlternatives(string name, IEnumerable<string> collection)
    {
        const int threshold = 1000;
        var alternatives = new List<(string Name, int Distance)>();

        foreach (var item in collection)
        {
            var lev = LevenshteinDistance(name.ToLowerInvariant(), item.ToLowerInvariant());
            if (lev <= name.Length / 3 || item.Contains(name, StringComparison.OrdinalIgnoreCase))
                alternatives.Add((item, lev));
        }

        return alternatives
            .OrderBy(a => a.Distance)
            .ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
            .Take(threshold)
            .Select(a => a.Name)
            .ToList();
    }

    private static int LevenshteinDistance(string s, string t)
    {
        if (string.IsNullOrEmpty(s)) return t.Length;
        if (string.IsNullOrEmpty(t)) return s.Length;

        var d = new int[s.Length + 1, t.Length + 1];
        for (var i = 0; i <= s.Length; i++) d[i, 0] = i;
        for (var j = 0; j <= t.Length; j++) d[0, j] = j;

        for (var i = 1; i <= s.Length; i++)
        {
            for (var j = 1; j <= t.Length; j++)
            {
                var cost = t[j - 1] == s[i - 1] ? 0 : 1;
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
            }
        }

        return d[s.Length, t.Length];
    }
}
