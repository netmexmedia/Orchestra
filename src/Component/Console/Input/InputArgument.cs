using Orchestra.Component.Console.Exception;

namespace Orchestra.Component.Console.Input;

public class InputArgument
{
    private object? _defaultValue;

    public string Name { get; }
    public InputArgumentMode Mode { get; }
    public string Description { get; }
    public IReadOnlyList<string> SuggestedValues { get; }

    public bool IsRequired => (Mode & InputArgumentMode.Required) != 0;
    public bool IsArray => (Mode & InputArgumentMode.IsArray) != 0;

    public object? DefaultValue
    {
        get => _defaultValue;
        set
        {
            if (IsRequired && value is not null)
                throw new LogicException("Cannot set a default value except for InputArgumentMode.Optional mode.");

            if (IsArray)
            {
                if (value is null)
                    value = Array.Empty<string>();
                else if (value is not IEnumerable<string>)
                    throw new LogicException("A default value for an array argument must be an enumerable of strings.");
            }

            _defaultValue = value;
        }
    }

    public InputArgument(
        string name,
        InputArgumentMode mode = InputArgumentMode.Optional,
        string description = "",
        object? defaultValue = null,
        IReadOnlyList<string>? suggestedValues = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidArgumentException("An argument name cannot be blank.");

        if ((mode & (InputArgumentMode.Required | InputArgumentMode.Optional)) == (InputArgumentMode.Required | InputArgumentMode.Optional))
            throw new InvalidArgumentException($"Argument mode \"{mode}\" is not valid.");

        if ((mode & (InputArgumentMode.Required | InputArgumentMode.Optional)) == 0)
            mode |= InputArgumentMode.Optional;

        Name = name;
        Mode = mode;
        Description = description;
        SuggestedValues = suggestedValues ?? [];
        DefaultValue = defaultValue;
    }
}
