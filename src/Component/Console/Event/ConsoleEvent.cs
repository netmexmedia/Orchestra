using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Event;

public class ConsoleEvent(Command? command, IInput input, IOutput output) : Contracts.EventDispatcher.Event
{
    public Command? Command { get; } = command;
    public IInput Input { get; } = input;
    public IOutput Output { get; } = output;
}