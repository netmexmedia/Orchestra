namespace Orchestra.Component.Config.Definition;

internal sealed record ValidationRule(
    Func<object?, bool> Predicate,
    Func<object?, object?>? Transform,
    string? ErrorMessage);