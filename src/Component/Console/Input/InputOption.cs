using Orchestra.Component.Console.Exception;

namespace Orchestra.Component.Console.Input;

public class InputOption
{
    private object? _defaultValue;

    public string Name { get; }
    public string? Shortcut { get; }
    public InputOptionMode Mode { get; }
    public string Description { get; }
    public IReadOnlyList<string> SuggestedValues { get; }

    public bool AcceptValue => IsValueRequired || IsValueOptional;
    public bool IsValueRequired => (Mode & InputOptionMode.ValueRequired) != 0;
    public bool IsValueOptional => (Mode & InputOptionMode.ValueOptional) != 0;
    public bool IsArray => (Mode & InputOptionMode.ValueIsArray) != 0;
    public bool IsNegatable => (Mode & InputOptionMode.ValueNegatable) != 0;

    public object? DefaultValue
    {
        get => _defaultValue;
        set
        {
            if ((Mode & InputOptionMode.ValueNone) != 0 && value is not null)
                throw new LogicException("Cannot set a default value when using InputOptionMode.ValueNone mode.");

            if (IsArray)
            {
                if (value is null)
                    value = Array.Empty<string>();
                else if (value is not IEnumerable<string>)
                    throw new LogicException("A default value for an array option must be an enumerable of strings.");
            }

            _defaultValue = AcceptValue || IsNegatable ? value : false;
        }
    }

    public InputOption(
        string name,
        string? shortcut = null,
        InputOptionMode mode = InputOptionMode.ValueNone,
        string description = "",
        object? defaultValue = null,
        IReadOnlyList<string>? suggestedValues = null)
    {
        if (name.StartsWith("--", StringComparison.Ordinal))
            name = name[2..];

        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidArgumentException("An option name cannot be blank.");

        if (!string.IsNullOrEmpty(shortcut))
        {
            var shortcuts = shortcut.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => s.TrimStart('-'))
                .Where(s => s.Length > 0)
                .ToArray();

            if (shortcuts.Length == 0)
                throw new InvalidArgumentException("An option shortcut cannot be empty.");

            shortcut = string.Join('|', shortcuts);
        }
        else
        {
            shortcut = null;
        }

        if ((mode & (InputOptionMode.ValueNone | InputOptionMode.ValueRequired | InputOptionMode.ValueOptional | InputOptionMode.ValueNegatable)) == 0)
            mode |= InputOptionMode.ValueNone;

        if ((mode & InputOptionMode.ValueNone) != 0 && (AcceptValue || IsArray || IsNegatable))
            throw new InvalidArgumentException($"Option mode \"{mode}\" is not valid.");

        if (IsNegatable && (AcceptValue || IsArray))
            throw new InvalidArgumentException($"Option mode \"{mode}\" is not valid.");

        Name = name;
        Shortcut = shortcut;
        Mode = mode;
        Description = description;
        SuggestedValues = suggestedValues ?? [];
        DefaultValue = defaultValue;
    }

    public IEnumerable<string> GetShortcuts()
        => string.IsNullOrEmpty(Shortcut) ? [] : Shortcut.Split('|');
}
