namespace Orchestra.Contracts.Console;

public interface ICommandLoader
{
    object Get(string name);
    bool Has(string name);
    IReadOnlyList<string> GetNames();
}