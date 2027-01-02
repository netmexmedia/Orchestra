using Orchestra.Component.Console;
using Orchestra.Component.Console.Event;
using Orchestra.Component.Console.Exception;
using Orchestra.Component.Console.Formatter;
using Orchestra.Component.Console.Helper;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Loader;
using Orchestra.Component.Console.Output;
using Orchestra.Component.Console.Style;
using Orchestra.Component.Console.Tester;
using Orchestra.Contracts.Console;
using Orchestra.Contracts.Console.Attribute;
using Xunit;

namespace Orchestra.Tests.Component.Console;

public class ConsoleTests
{
    private sealed class CapturingConsoleOutput : ConsoleOutput
    {
        public List<string> Lines { get; } = [];
        public List<string> Successes { get; } = [];
        public List<string> Errors { get; } = [];

        public override void WriteLine(string message = "") => Lines.Add(message);
        public override void Success(string message) => Successes.Add(message);
        public override void Error(string message) => Errors.Add(message);
    }

    [AsCommand("app:greet", "Greets a user", Aliases = ["greet"])]
    private sealed class GreetCommand : Command
    {
        public override void Configure()
        {
            AddArgument("name", required: true, description: "Person to greet");
            AddArgument("greeting", required: false, description: "Greeting prefix", defaultValue: "Hello");
            AddOption("shout", shortcut: "s", description: "Uppercase output");
        }

        public override Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
        {
            var text = $"{input.GetArgument("greeting")}, {input.GetArgument("name")}!";
            if (input.HasOption("shout"))
                text = text.ToUpperInvariant();

            output.Success(text);
            return Task.FromResult(Success);
        }
    }

    [AsCommand("app:deploy", "Deploys environments")]
    private sealed class DeployCommand : Command
    {
        public override void Configure()
        {
            AddArgument("targets", InputArgumentMode.Required | InputArgumentMode.IsArray, "Target servers");
            AddOption("env", "e", InputOptionMode.ValueRequired, "Environment", "prod");
            AddOption("tag", "t", InputOptionMode.ValueRequired | InputOptionMode.ValueIsArray, "Tags");
            AddOption("cache", null, InputOptionMode.ValueNegatable, "Enable cache", true);
        }

        public override Task<int> ExecuteAsync(IInput input, IOutput output, CancellationToken cancellationToken = default)
        {
            var targets = string.Join(",", (IEnumerable<string>)input.GetArgument("targets")!);
            var tags = string.Join(",", (IEnumerable<string>)input.GetOption("tag")!);
            var env = input.GetOption("env");
            var cache = input.GetOption("cache");
            output.WriteLine($"env={env};targets={targets};tags={tags};cache={cache}");
            return Task.FromResult(Success);
        }
    }

    [AsCommand("app:secret", "Hidden internal command", Hidden = true)]
    private sealed class HiddenCommand : Command
    {
        public override Task<int> ExecuteAsync(IInput input, IOutput output, CancellationToken cancellationToken = default)
        {
            output.WriteLine("secret-executed");
            return Task.FromResult(Success);
        }
    }

    private sealed class UnnamedCommand : Command
    {
        public override Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
            => Task.FromResult(Success);
    }

    [Fact]
    public async Task RunAsync_ExecutesCommand_WithArgumentsDefaultValuesAndShortOption()
    {
        var app = new ConsoleApplication();
        app.Add(new GreetCommand());
        var output = new CapturingConsoleOutput();

        var exitCode = await app.RunAsync(["app:greet", "Alice", "-s"], output);

        Assert.Equal(Command.Success, exitCode);
        Assert.Contains("HELLO, ALICE!", output.Successes);
    }

    [Fact]
    public async Task RunAsync_ResolvesCommandByAlias()
    {
        var app = new ConsoleApplication();
        app.Add(new GreetCommand());
        var output = new CapturingConsoleOutput();

        var exitCode = await app.RunAsync(["greet", "Bob"], output);

        Assert.Equal(Command.Success, exitCode);
        Assert.Contains("Hello, Bob!", output.Successes);
    }

    [Fact]
    public async Task RunAsync_MissingRequiredArgument_ReturnsFailureAndReportsError()
    {
        var app = new ConsoleApplication();
        app.Add(new GreetCommand());
        var output = new CapturingConsoleOutput();

        var exitCode = await app.RunAsync(["app:greet"], output);

        Assert.Equal(Command.Failure, exitCode);
        Assert.Contains(output.Errors, e => e.Contains("name"));
    }

    [Fact]
    public async Task RunAsync_UnknownCommand_SuggestsAlternativesAndListsCommands()
    {
        var app = new ConsoleApplication();
        app.Add(new GreetCommand());
        app.Add(new HiddenCommand());
        var output = new CapturingConsoleOutput();

        var exitCode = await app.RunAsync(["app:gret"], output);

        Assert.Equal(Command.Failure, exitCode);
        Assert.Contains(output.Errors, e => e.Contains("app:greet"));
        Assert.Contains(output.Lines, l => l.Contains("app:greet"));
        Assert.DoesNotContain(output.Lines, l => l.Contains("app:secret"));
    }

    [Fact]
    public async Task RunAsync_HelpFlag_PrintsUsageWithoutExecutingCommand()
    {
        var app = new ConsoleApplication();
        app.Add(new GreetCommand());
        var output = new CapturingConsoleOutput();

        var exitCode = await app.RunAsync(["app:greet", "--help"], output);

        Assert.Equal(Command.Success, exitCode);
        Assert.Empty(output.Successes);
        Assert.Contains(output.Lines, l => l.Contains("Usage:"));
    }

    [Fact]
    public void Add_UnnamedCommandWithoutAttribute_ThrowsInvalidCommandException()
    {
        var app = new ConsoleApplication();
        var ex = Assert.Throws<InvalidCommandException>(() => app.Add(new UnnamedCommand()));
        Assert.IsAssignableFrom<IConsoleException>(ex);
    }

    [Fact]
    public void ConsoleInput_MissingRequiredArgument_ThrowsMissingInputException()
    {
        var defs = new[] { new ArgumentDefinition("target", Required: true) };
        var ex = Assert.Throws<MissingInputException>(() => new ConsoleInput([], defs));
        Assert.IsAssignableFrom<IConsoleException>(ex);
        Assert.Equal("target", ex.ArgumentName);
    }

    [Fact]
    public async Task ArgvInput_ParsesArrayArgumentsOptionsNegationAndEndOfOptions()
    {
        var cmd = new DeployCommand();
        var input = new ArgvInput(["--env=staging", "-t", "v1", "--tag=v2", "--no-cache", "--", "-web1", "web2"]);
        var output = new BufferedOutput();

        var exitCode = await cmd.RunAsync(input, output);

        Assert.Equal(Command.Success, exitCode);
        Assert.Equal("env=staging;targets=-web1,web2;tags=v1,v2;cache=False", output.Fetch().Trim());
    }

    [Fact]
    public void StringInput_TokenizesQuotedAndEscapedArguments()
    {
        var def = new InputDefinition([
            new InputArgument("first", InputArgumentMode.Required),
            new InputArgument("second", InputArgumentMode.Required)
        ]);
        var input = new StringInput("\"hello world\" 'single \\\"quoted\\\"'", def);

        Assert.Equal("hello world", input.GetArgument("first"));
        Assert.Equal("single \"quoted\"", input.GetArgument("second"));
    }

    [Fact]
    public void OutputFormatter_AppliesAndStripsAnsiTags()
    {
        var decorated = new OutputFormatter(decorated: true);
        var plain = new OutputFormatter(decorated: false);

        var ansi = decorated.Format("<info>OK</info> <fg=yellow;options=bold>Warn</>");
        var stripped = plain.Format("<info>OK</info> <fg=yellow;options=bold>Warn</>");

        Assert.Contains("\x1b[32mOK\x1b[39m", ansi);
        Assert.Contains("\x1b[33;1mWarn\x1b[39;22m", ansi);
        Assert.Equal("OK Warn", stripped);
    }

    [Fact]
    public void BufferedOutput_RespectsVerbosityLevels()
    {
        var output = new BufferedOutput(OutputVerbosity.Normal);

        output.WriteLine("normal");
        output.WriteLine("verbose", OutputVerbosity.Verbose);
        output.WriteLine("debug", OutputVerbosity.Debug);

        var text = output.Fetch();
        Assert.Contains("normal", text);
        Assert.DoesNotContain("verbose", text);
        Assert.DoesNotContain("debug", text);
    }

    [Fact]
    public void QuestionHelper_HandlesConfirmationChoiceAndValidation()
    {
        var helper = new QuestionHelper();
        var input = new ArrayInput(new Dictionary<string, object?>())
        {
            IsInteractive = true,
            InputStream = new StringReader("no\n1\n")
        };
        var output = new BufferedOutput();

        var confirmed = helper.Ask(input, output, new ConfirmationQuestion("Continue?", true));
        var chosen = helper.Ask(input, output, new ChoiceQuestion("Pick color", ["red", "green", "blue"], "red"));

        Assert.Equal(false, confirmed);
        Assert.Equal("green", chosen);
    }

    [Fact]
    public async Task CommandTester_And_FactoryCommandLoader_WorkEndToEnd()
    {
        var app = new ConsoleApplication();
        app.CommandLoader = new FactoryCommandLoader(new Dictionary<string, Func<Command>>
        {
            ["app:deploy"] = () => new DeployCommand()
        });

        Assert.True(app.Has("app:deploy"));
        var command = app.Get("app:deploy");
        var tester = new CommandTester(command);

        var exitCode = await tester.ExecuteAsync(new Dictionary<string, object?>
        {
            ["targets"] = new List<string> { "node1", "node2" },
            ["--env"] = "qa"
        });

        Assert.Equal(Command.Success, exitCode);
        Assert.Contains("env=qa;targets=node1,node2", tester.GetDisplay());
    }

    [Fact]
    public async Task ConsoleApplication_DispatchesCommandAndTerminateEvents()
    {
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        var events = new List<string>();

        dispatcher.AddListener<ConsoleCommandEvent>(e =>
        {
            events.Add($"command:{e.Command?.Name}");
        });
        dispatcher.AddListener<ConsoleTerminateEvent>(e =>
        {
            events.Add($"terminate:{e.ExitCode}");
        });

        var app = new ConsoleApplication { EventDispatcher = dispatcher };
        app.Add(new HiddenCommand());

        var exitCode = await app.RunAsync(new ArgvInput(["app:secret"]), new BufferedOutput());

        Assert.Equal(Command.Success, exitCode);
        Assert.Equal(["command:app:secret", "terminate:0"], events);
    }

    [Fact]
    public void OrchestraStyle_FormatsTitleSectionNoteAndTable()
    {
        var output = new CapturingConsoleOutput();
        var style = new OrchestraStyle(new ConsoleInput([]), output);

        style.Title("Header");
        style.Section("Sub");
        style.Note("Heads up");
        style.Table(["Col1", "Col2"], [["A", "B"]]);

        Assert.Contains("<comment>Header</comment>", output.Lines);
        Assert.Contains("<comment>======</comment>", output.Lines);
        Assert.Contains("<comment>Sub</comment>", output.Lines);
        Assert.Contains("<comment>---</comment>", output.Lines);
        Assert.Contains(" ! [NOTE] Heads up", output.Lines);
    }
}
