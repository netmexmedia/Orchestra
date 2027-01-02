namespace Orchestra.Contracts.Console;

public interface IOutputFormatterStyle
{
    void SetForeground(string? color);
    void SetBackground(string? color);
    void SetOption(string option);
    void UnsetOption(string option);
    void SetOptions(IEnumerable<string> options);
    string Apply(string text);
}