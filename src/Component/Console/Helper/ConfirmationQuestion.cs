using System.Text.RegularExpressions;

namespace Orchestra.Component.Console.Helper;

public partial class ConfirmationQuestion : Question
{
    private readonly Regex _trueAnswerRegex;

    public ConfirmationQuestion(string question, bool defaultValue = true, string trueAnswerRegex = "^y")
        : base(question, defaultValue)
    {
        _trueAnswerRegex = new Regex(trueAnswerRegex, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        Normalizer = answer =>
        {
            if (answer is bool b)
                return b;

            var str = answer?.ToString()?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(str))
                return defaultValue;

            return _trueAnswerRegex.IsMatch(str);
        };
    }
}