using Orchestra.Component.Console.Exception;

namespace Orchestra.Component.Console.Helper;

public class ChoiceQuestion : Question
{
    public IReadOnlyList<string> Choices { get; }
    public bool IsMultiselect { get; set; }
    public string ErrorMessage { get; set; } = "Value \"{0}\" is invalid";
    public string Prompt { get; set; } = " > ";

    public ChoiceQuestion(string question, IReadOnlyList<string> choices, object? defaultValue = null)
        : base(question, defaultValue)
    {
        if (choices.Count == 0)
            throw new LogicException("Choice question must have at least 1 choice available.");

        Choices = choices;
        Validator = ValidateChoice;
    }

    private object? ValidateChoice(object? selected)
    {
        if (selected is null)
            throw new InvalidArgumentException(string.Format(ErrorMessage, string.Empty));

        var raw = selected.ToString() ?? string.Empty;
        var parts = IsMultiselect
            ? raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : [raw.Trim()];

        var resolved = new List<string>();
        foreach (var part in parts)
        {
            if (int.TryParse(part, out var index) && index >= 0 && index < Choices.Count)
            {
                resolved.Add(Choices[index]);
                continue;
            }

            var match = Choices.FirstOrDefault(c => string.Equals(c, part, StringComparison.OrdinalIgnoreCase));
            if (match is null)
                throw new InvalidArgumentException(string.Format(ErrorMessage, part));

            resolved.Add(match);
        }

        return IsMultiselect ? resolved : resolved[0];
    }
}