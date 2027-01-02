using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Output;

public class ConsoleOutput : StreamOutput
{
    private readonly List<ConsoleSectionOutput> _sections = [];

    public IOutput ErrorOutput { get; set; }

    public ConsoleOutput(
        OutputVerbosity verbosity = OutputVerbosity.Normal,
        bool? decorated = null,
        IOutputFormatter? formatter = null)
        : base(System.Console.Out, verbosity, decorated, formatter)
    {
        ErrorOutput = new StreamOutput(System.Console.Error, verbosity, decorated, Formatter);
    }

    public ConsoleSectionOutput Section()
        => new(Stream, _sections, Verbosity, IsDecorated, Formatter);

    public virtual void WriteLine(string message = "")
        => Write(message, newLine: true, OutputVerbosity.Normal);

    public override void WriteLine(string message = "", OutputVerbosity verbosity = OutputVerbosity.Normal)
    {
        if (Verbosity < verbosity)
            return;

        if (verbosity == OutputVerbosity.Normal)
            WriteLine(message);
        else
            Write(message, newLine: true, verbosity);
    }

    public virtual void Success(string message)
        => WriteLine($"<info>{ConsoleConstants.SuccessPrefix}{message}</info>");

    public virtual void Error(string message)
        => ErrorOutput.WriteLine($"<error>{ConsoleConstants.ErrorPrefix}{message}</error>");
}