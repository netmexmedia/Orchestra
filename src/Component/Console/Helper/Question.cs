using Orchestra.Component.Console.Exception;

namespace Orchestra.Component.Console.Helper;

public class Question(string question, object? defaultValue = null)
{
    private int? _maxAttempts;

    public string Text { get; } = question;
    public object? DefaultValue { get; } = defaultValue;
    public bool IsHidden { get; set; }
    public bool IsHiddenFallback { get; set; } = true;
    public bool IsTrimmable { get; set; } = true;
    public IReadOnlyList<string>? AutocompleterValues { get; set; }
    public Func<object?, object?>? Validator { get; set; }
    public Func<object?, object?>? Normalizer { get; set; }

    public int? MaxAttempts
    {
        get => _maxAttempts;
        set
        {
            if (value is <= 0)
                throw new InvalidArgumentException("Maximum number of attempts must be a positive integer.");
            _maxAttempts = value;
        }
    }
}