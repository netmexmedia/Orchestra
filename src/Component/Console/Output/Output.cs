using Orchestra.Component.Console.Formatter;
using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Output;

public abstract class Output : IOutput
{
    public IOutputFormatter Formatter { get; set; }
    public OutputVerbosity Verbosity { get; set; }

    public bool IsDecorated
    {
        get => Formatter.IsDecorated;
        set => Formatter.IsDecorated = value;
    }

    public bool IsQuiet => Verbosity == OutputVerbosity.Quiet;
    public bool IsVerbose => Verbosity >= OutputVerbosity.Verbose;
    public bool IsVeryVerbose => Verbosity >= OutputVerbosity.VeryVerbose;
    public bool IsDebug => Verbosity >= OutputVerbosity.Debug;

    protected Output(OutputVerbosity verbosity = OutputVerbosity.Normal, bool decorated = false, IOutputFormatter? formatter = null)
    {
        Verbosity = verbosity;
        Formatter = formatter ?? new OutputFormatter(decorated);
        if (formatter is not null)
            Formatter.IsDecorated = decorated;
    }

    public virtual void Write(string message, bool newLine = false, OutputVerbosity verbosity = OutputVerbosity.Normal)
    {
        if (Verbosity < verbosity)
            return;

        var formatted = Formatter.Format(message);
        DoWrite(formatted, newLine);
    }

    public virtual void Write(IEnumerable<string> messages, bool newLine = false, OutputVerbosity verbosity = OutputVerbosity.Normal)
    {
        foreach (var message in messages)
            Write(message, newLine, verbosity);
    }

    public virtual void WriteLine(string message = "", OutputVerbosity verbosity = OutputVerbosity.Normal)
        => Write(message, newLine: true, verbosity);

    public virtual void WriteLine(IEnumerable<string> messages, OutputVerbosity verbosity = OutputVerbosity.Normal)
        => Write(messages, newLine: true, verbosity);

    protected abstract void DoWrite(string message, bool newLine);
}