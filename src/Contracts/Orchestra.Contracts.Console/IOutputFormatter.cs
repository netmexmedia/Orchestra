namespace Orchestra.Contracts.Console;

public interface IOutputFormatter
{
    bool IsDecorated { get; set; }
    void SetStyle(string name, IOutputFormatterStyle style);
    bool HasStyle(string name);
    IOutputFormatterStyle GetStyle(string name);
    string Format(string? message);
}