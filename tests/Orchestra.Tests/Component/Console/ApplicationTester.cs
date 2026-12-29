using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;
using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Tester;

public class ApplicationTester(ConsoleApplication application)
{
    private ArrayInput? _input;
    private BufferedOutput? _output;
    private IReadOnlyList<string> _inputs = [];
    private int? _statusCode;

    public IInput? Input => _input;
    public IOutput? Output => _output;
    public int StatusCode => _statusCode ?? throw new InvalidOperationException("Application has not been executed yet.");

    public ApplicationTester SetInputs(IEnumerable<string> inputs)
    {
        _inputs = [.. inputs];
        return this;
    }

    public async Task<int> RunAsync(
        IDictionary<string, object?>? input = null,
        bool interactive = true,
        bool decorated = false,
        OutputVerbosity verbosity = OutputVerbosity.Normal,
        CancellationToken cancellationToken = default)
    {
        application.AutoExit = false;

        var parameters = input is not null
            ? new Dictionary<string, object?>(input, StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        _input = new ArrayInput(parameters) { IsInteractive = interactive };
        if (_inputs.Count > 0)
            _input.InputStream = new StringReader(string.Join(Environment.NewLine, _inputs) + Environment.NewLine);

        _output = new BufferedOutput(verbosity, decorated);
        _statusCode = await application.RunAsync(_input, _output, cancellationToken);
        return _statusCode.Value;
    }

    public string GetDisplay(bool normalize = false)
    {
        var display = _output?.Peek() ?? string.Empty;
        return normalize ? display.Replace("\r\n", "\n") : display;
    }
}