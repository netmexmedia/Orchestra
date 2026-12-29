namespace Orchestra.Component.Console.Input;

public record OptionDefinition(
    string Name,
    string? Shortcut = null,
    string Description = "",
    InputOptionMode Mode = InputOptionMode.ValueNone,
    object? DefaultValue = null);