using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Output;

public sealed class NullOutput : Output
{
    public NullOutput() : base(OutputVerbosity.Quiet, decorated: false) { }

    protected override void DoWrite(string message, bool newLine) { }
}