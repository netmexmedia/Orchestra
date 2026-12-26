namespace Orchestra.Component.DependencyInjection;

public record ServiceTag(string Name, IReadOnlyDictionary<string, object?> Attributes);