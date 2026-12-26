# Orchestra.Component.Console

A Symfony-inspired CLI application runner supporting commands, positional arguments, short/long options, automatic help output, and styled terminal formatting.

## Dependencies
- None (standalone BCL library)

## Basic Usage

```csharp
[AsCommand("app:greet", "Greets a user")]
public class GreetCommand : Command
{
    public override void Configure()
    {
        AddArgument("name", required: true, description: "User name");
        AddOption("shout", shortcut: "s", description: "Uppercase greeting");
    }

    public override Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var msg = \$"Hello, {input.GetArgument("name")}!";
        output.Success(input.HasOption("shout") ? msg.ToUpperInvariant() : msg);
        return Task.FromResult(Success);
    }
}

var app = new ConsoleApplication("Orchestra", "1.2.0");
app.Add(new GreetCommand());
return await app.RunAsync(args);
```

## Key Features & Extension Points
* `Command` & `[AsCommand]`: Define reusable commands with `Configure()` (`AddArgument`, `AddOption`) and `ExecuteAsync(...)`.
* `ConsoleInput`: Parses positional arguments, default values, `--long` options, and `-s` short option aliases.
* `OrchestraStyle`: Provides `Title`, `Section`, `Note`, `Success`, `Error`, and `Table` helpers.
* Built-in Help: Supports `list` and `--help` / `-h` globally and per command.

## Exceptions (`IConsoleException`)

| Exception                  | When Thrown                                   |
|----------------------------|-----------------------------------------------|
| `InvalidCommandException`  | A command is registered without a valid name. |
| `CommandNotFoundException` | Referencing an undefined command name.        |
| `MissingInputException`    | A required positional argument is omitted.    |
