using System.Text;
using Orchestra.Component.Console.Exception;

namespace Orchestra.Component.Console.Input;

public class StringInput : ArgvInput
{
    public StringInput(string input, InputDefinition? definition = null)
        : base(Tokenize(input), definition)
    {
    }

    public static IReadOnlyList<string> Tokenize(string input)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();
        char? quoteChar = null;
        var hasToken = false;

        for (var i = 0; i < input.Length; i++)
        {
            var c = input[i];

            if (c == '\\' && i + 1 < input.Length && (input[i + 1] == '"' || input[i + 1] == '\'' || input[i + 1] == '\\'))
            {
                current.Append(input[++i]);
                hasToken = true;
                continue;
            }

            if (quoteChar is not null)
            {
                if (c == quoteChar)
                {
                    quoteChar = null;
                }
                else
                {
                    current.Append(c);
                }
                hasToken = true;
                continue;
            }

            if (c is '"' or '\'')
            {
                quoteChar = c;
                hasToken = true;
                continue;
            }

            if (char.IsWhiteSpace(c))
            {
                if (hasToken)
                {
                    tokens.Add(current.ToString());
                    current.Clear();
                    hasToken = false;
                }
                continue;
            }

            current.Append(c);
            hasToken = true;
        }

        if (quoteChar is not null)
            throw new InvalidArgumentException($"Unable to parse input near \"{input}\": unclosed quote.");

        if (hasToken)
            tokens.Add(current.ToString());

        return tokens;
    }
}