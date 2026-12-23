namespace Orchestra.Component.Config.Loader;

public interface IYamlFileParser
{
    Dictionary<string, object?> ParseFile(string filePath);
}