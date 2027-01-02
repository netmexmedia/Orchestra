namespace Orchestra.Contracts.Config;

public interface IFileLocator
{
    string Locate(string name, string? currentPath = null);
    IReadOnlyList<string> LocateAll(string name, string? currentPath = null);
}