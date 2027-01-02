using System.Text;
using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Output;

public class BufferedOutput(
    OutputVerbosity verbosity = OutputVerbosity.Normal,
    bool decorated = false,
    IOutputFormatter? formatter = null)
    : Output(verbosity, decorated, formatter)
{
    private readonly Lock _bufferLock = new();
    private readonly StringBuilder _buffer = new();

    public string Fetch()
    {
        lock (_bufferLock)
        {
            var content = _buffer.ToString();
            _buffer.Clear();
            return content;
        }
    }

    public string Peek()
    {
        lock (_bufferLock)
            return _buffer.ToString();
    }

    protected override void DoWrite(string message, bool newLine)
    {
        lock (_bufferLock)
        {
            if (newLine)
                _buffer.AppendLine(message);
            else
                _buffer.Append(message);
        }
    }
}