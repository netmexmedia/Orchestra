using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Event;

public class ConsoleErrorEvent(IInput input, IOutput output, System.Exception error, Command? command = null)
    : ConsoleEvent(command, input, output)
{
    private int? _exitCode;

    public System.Exception Error { get; set; } = error;

    public int ExitCode
    {
        get
        {
            if (_exitCode is { } code)
                return code;

            return Error.HResult != 0 ? Error.HResult : Command.Failure;
        }
        set => _exitCode = value;
    }
}