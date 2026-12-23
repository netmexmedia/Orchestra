namespace Orchestra.Component.Console;

public record ArgumentDefinition(string Name, bool Required = false, string Description = "", string? DefaultValue = null);
