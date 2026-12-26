namespace Orchestra.Component.DependencyInjection;

public static class ServiceTagExtensions
{
    public static T GetAttribute<T>(this ServiceTag tag, string key, T defaultValue)
        => tag.Attributes.TryGetValue(key, out var value) && value is T typed
            ? typed
            : defaultValue;

    public static T? GetAttributeOrDefault<T>(this ServiceTag tag, string key)
        => tag.Attributes.TryGetValue(key, out var value) && value is T typed
            ? typed
            : default;
}