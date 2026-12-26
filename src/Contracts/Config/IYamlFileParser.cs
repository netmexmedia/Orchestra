namespace Orchestra.Contracts.Config;

public interface IYamlFileParser
{
    Dictionary<string, object?> ParseFile(string filePath);
    Dictionary<string, object?> ParseStream(Stream stream);
}