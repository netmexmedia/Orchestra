using System.Runtime.InteropServices;
using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Event;

public class ConsoleSignalEvent(Command? command, IInput input, IOutput output, PosixSignal signal)
    : ConsoleEvent(command, input, output)
{
    public PosixSignal Signal { get; } = signal;
    public int? ExitCode { get; set; }
}