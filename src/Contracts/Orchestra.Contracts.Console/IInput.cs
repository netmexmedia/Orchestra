namespace Orchestra.Contracts.Console;

public interface IInput
{
    string? FirstArgument { get; }
    bool IsInteractive { get; set; }
    TextReader InputStream { get; set; }

    bool HasParameterOption(string[] values, bool onlyParams = false);
    string? GetParameterOption(string[] values, string? defaultValue = null, bool onlyParams = false);

    void Validate();

    IReadOnlyDictionary<string, object?> Arguments { get; }
    object? GetArgument(string name);
    void SetArgument(string name, object? value);
    bool HasArgument(string name);

    IReadOnlyDictionary<string, object?> Options { get; }
    object? GetOption(string name);
    void SetOption(string name, object? value);
    bool HasOption(string name);
}