using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Event;

public class ConsoleTerminateEvent(Command? command, IInput input, IOutput output, int exitCode)
    : ConsoleEvent(command, input, output)
{
    public int ExitCode { get; set; } = exitCode;
}