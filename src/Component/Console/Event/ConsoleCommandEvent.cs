using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Event;

public class ConsoleCommandEvent(Command? command, IInput input, IOutput output)
    : ConsoleEvent(command, input, output)
{
    public const int ReturnCodeDisabled = 113;

    public bool CommandShouldRun { get; private set; } = true;

    public void DisableCommand() => CommandShouldRun = false;
    public void EnableCommand() => CommandShouldRun = true;
}