namespace Orchestra.Component.Validator.Context;

public static class PropertyPath
{
    public static string Append(string basePath, string subPath)
    {
        if (string.IsNullOrEmpty(subPath))
            return basePath;

        if (string.IsNullOrEmpty(basePath))
            return subPath;

        return subPath.StartsWith('[') ? $"{basePath}{subPath}" : $"{basePath}.{subPath}";
    }

    public static string ToCamelCase(string name)
        => string.IsNullOrEmpty(name) || char.IsLower(name[0])
            ? name
            : char.ToLowerInvariant(name[0]) + name[1..];
}