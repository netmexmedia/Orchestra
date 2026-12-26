using Orchestra.Component.Console;
using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Exception;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;
using Orchestra.Component.Console.Style;
using Xunit;

namespace Orchestra.Tests.Component.Console;

public class ConsoleTests
{
    private sealed class BufferedOutput : ConsoleOutput
    {
        public List<string> Lines { get; } = [];
        public List<string> Successes { get; } = [];
        public List<string> Errors { get; } = [];

        public override void WriteLine(string message = "") => Lines.Add(message);
        public override void Success(string message) => Successes.Add(message);
        public override void Error(string message) => Errors.Add(message);
    }

    [AsCommand("app:greet", "Greets a user")]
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
        var output = new BufferedOutput();

        var exitCode = await app.RunAsync(["app:greet", "Alice", "-s"], output);

        Assert.Equal(Command.Success, exitCode);
        Assert.Contains("HELLO, ALICE!", output.Successes);
    }

    [Fact]
    public async Task RunAsync_MissingRequiredArgument_ReturnsFailureAndReportsError()
    {
        var app = new ConsoleApplication();
        app.Add(new GreetCommand());
        var output = new BufferedOutput();

        var exitCode = await app.RunAsync(["app:greet"], output);

        Assert.Equal(Command.Failure, exitCode);
        Assert.Contains(output.Errors, e => e.Contains("name"));
    }

    [Fact]
    public async Task RunAsync_UnknownCommand_ReturnsFailureAndListsAvailableCommands()
    {
        var app = new ConsoleApplication();
        app.Add(new GreetCommand());
        var output = new BufferedOutput();

        var exitCode = await app.RunAsync(["app:unknown"], output);

        Assert.Equal(Command.Failure, exitCode);
        Assert.Contains(output.Errors, e => e.Contains("app:unknown"));
        Assert.Contains(output.Lines, l => l.Contains("app:greet"));
    }

    [Fact]
    public async Task RunAsync_HelpFlag_PrintsUsageWithoutExecutingCommand()
    {
        var app = new ConsoleApplication();
        app.Add(new GreetCommand());
        var output = new BufferedOutput();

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
    public void OrchestraStyle_FormatsTitleSectionNoteAndTable()
    {
        var output = new BufferedOutput();
        var style = new OrchestraStyle(new ConsoleInput([]), output);

        style.Title("Header");
        style.Section("Sub");
        style.Note("Heads up");
        style.Table(["Col1", "Col2"], [["A", "B"]]);

        Assert.Contains("Header", output.Lines);
        Assert.Contains("======", output.Lines);
        Assert.Contains("Sub", output.Lines);
        Assert.Contains("---", output.Lines);
        Assert.Contains(" ! [NOTE] Heads up", output.Lines);
    }
}
