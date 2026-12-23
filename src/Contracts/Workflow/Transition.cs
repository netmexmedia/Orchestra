namespace Orchestra.Contracts.Workflow;

public record Transition(string Name, IReadOnlyList<string> FromStates, string ToState);