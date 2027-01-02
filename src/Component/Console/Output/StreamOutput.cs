using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Output;

public class StreamOutput : Output
{
    private readonly Lock _writeLock = new();
    public TextWriter Stream { get; }

    public StreamOutput(
        TextWriter stream,
        OutputVerbosity verbosity = OutputVerbosity.Normal,
        bool? decorated = null,
        IOutputFormatter? formatter = null)
        : base(verbosity, decorated ?? DetectDecorated(stream), formatter)
    {
        ArgumentNullException.ThrowIfNull(stream);
        Stream = stream;
    }

    protected override void DoWrite(string message, bool newLine)
    {
        lock (_writeLock)
        {
            if (newLine)
                Stream.WriteLine(message);
            else
                Stream.Write(message);

            Stream.Flush();
        }
    }

    private static bool DetectDecorated(TextWriter stream)
    {
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NO_COLOR")))
            return false;

        if (stream == System.Console.Out)
            return !System.Console.IsOutputRedirected;

        if (stream == System.Console.Error)
            return !System.Console.IsErrorRedirected;

        return false;
    }
}