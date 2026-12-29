namespace Orchestra.Contracts.Console;

public interface IOutput
{
    IOutputFormatter Formatter { get; set; }
    bool IsDecorated { get; set; }
    OutputVerbosity Verbosity { get; set; }

    bool IsQuiet { get; }
    bool IsVerbose { get; }
    bool IsVeryVerbose { get; }
    bool IsDebug { get; }

    void Write(string message, bool newLine = false, OutputVerbosity verbosity = OutputVerbosity.Normal);
    void Write(IEnumerable<string> messages, bool newLine = false, OutputVerbosity verbosity = OutputVerbosity.Normal);
    void WriteLine(string message = "", OutputVerbosity verbosity = OutputVerbosity.Normal);
    void WriteLine(IEnumerable<string> messages, OutputVerbosity verbosity = OutputVerbosity.Normal);
}