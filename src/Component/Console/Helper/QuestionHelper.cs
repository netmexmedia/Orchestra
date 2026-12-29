using Orchestra.Component.Console.Exception;
using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Helper;

public class QuestionHelper : Helper
{
    public override string Name => "question";

    public object? Ask(IInput input, IOutput output, Question question)
    {
        if (!input.IsInteractive)
            return ValidateAndNormalize(question, question.DefaultValue);

        if (question.Validator is null)
            return DoAsk(input, output, question);

        var attempts = 0;
        System.Exception? lastError = null;

        while (question.MaxAttempts is null || attempts < question.MaxAttempts)
        {
            if (lastError is not null)
                output.WriteLine($"<error>{lastError.Message}</error>");

            try
            {
                return DoAsk(input, output, question);
            }
            catch (RuntimeException ex)
            {
                lastError = ex;
                attempts++;
            }
        }

        throw lastError!;
    }

    private static object? DoAsk(IInput input, IOutput output, Question question)
    {
        WritePrompt(output, question);

        string? answer;
        if (question.IsHidden && input.InputStream == System.Console.In && !System.Console.IsInputRedirected)
        {
            answer = ReadHiddenLine();
            output.WriteLine();
        }
        else
        {
            answer = input.InputStream.ReadLine();
            if (answer is null)
                throw new RuntimeException("Aborted.");
        }

        if (question.IsTrimmable)
            answer = answer.Trim();

        object? value = string.IsNullOrEmpty(answer) ? question.DefaultValue : answer;
        return ValidateAndNormalize(question, value);
    }

    private static object? ValidateAndNormalize(Question question, object? value)
    {
        if (question.Normalizer is not null)
            value = question.Normalizer(value);

        if (question.Validator is not null)
            value = question.Validator(value);

        return value;
    }

    private static void WritePrompt(IOutput output, Question question)
    {
        var defaultSuffix = question.DefaultValue is not null && question is not ChoiceQuestion
            ? $" [<comment>{question.DefaultValue}</comment>]"
            : string.Empty;

        output.Write($" <info>{question.Text}</info>{defaultSuffix}: ");

        if (question is ChoiceQuestion choice)
        {
            output.WriteLine();
            for (var i = 0; i < choice.Choices.Count; i++)
                output.WriteLine($"  [<comment>{i}</comment>] {choice.Choices[i]}");

            output.Write(choice.Prompt);
        }
    }

    private static string ReadHiddenLine()
    {
        var chars = new List<char>();
        while (true)
        {
            var key = System.Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
                break;

            if (key.Key == ConsoleKey.Backspace && chars.Count > 0)
                chars.RemoveAt(chars.Count - 1);
            else if (!char.IsControl(key.KeyChar))
                chars.Add(key.KeyChar);
        }
        return new string([.. chars]);
    }
}
