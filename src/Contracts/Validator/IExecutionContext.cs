namespace Orchestra.Contracts.Validator;

public interface IExecutionContext
{
    object? Root { get; }
    object? Object { get; }
    string PropertyPath { get; }
    string Group { get; }
    ConstraintViolationList Violations { get; }

    IConstraintViolationBuilder BuildViolation(string message, IReadOnlyDictionary<string, object?>? parameters = null);
    void AddViolation(string message, IReadOnlyDictionary<string, object?>? parameters = null);
}