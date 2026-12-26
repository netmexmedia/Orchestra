namespace Orchestra.Component.Console.Input;

public record ArgumentDefinition(string Name, bool Required = false, string Description = "", string? DefaultValue = null);