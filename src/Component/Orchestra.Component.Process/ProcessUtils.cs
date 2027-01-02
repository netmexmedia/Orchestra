using System.Runtime.InteropServices;
using System.Text;
using Orchestra.Component.Process.Exception;

namespace Orchestra.Component.Process;

public static class ProcessUtils
{
    public static string EscapeArgument(string? argument)
    {
        argument ??= string.Empty;

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            if (argument.Length == 0)
            {
                return "\"\"";
            }

            // Windows cmd.exe / CreateProcess escaping rules
            var sb = new StringBuilder();
            var quote = argument.Any(c => char.IsWhiteSpace(c) || c is '"' or '^' or '&' or '|' or '<' or '>' or '(' or ')' or '%' or '!');

            if (quote)
            {
                sb.Append('"');
            }

            var backslashCount = 0;
            foreach (var ch in argument)
            {
                if (ch == '\\')
                {
                    backslashCount++;
                }
                else if (ch == '"')
                {
                    sb.Append('\\', backslashCount * 2 + 1);
                    sb.Append('"');
                    backslashCount = 0;
                }
                else
                {
                    if (backslashCount > 0)
                    {
                        sb.Append('\\', backslashCount);
                        backslashCount = 0;
                    }
                    sb.Append(ch);
                }
            }

            if (backslashCount > 0)
            {
                sb.Append('\\', quote ? backslashCount * 2 : backslashCount);
            }

            if (quote)
            {
                sb.Append('"');
            }

            return sb.ToString();
        }

        // POSIX single-quote escaping: wrap in '...' and replace ' with '\''
        return "'" + argument.Replace("'", "'\\''", StringComparison.Ordinal) + "'";
    }

    public static object? ValidateInput(string caller, object? input)
    {
        return input switch
        {
            null => null,
            string s => s,
            byte[] bytes => bytes,
            Stream stream => stream,
            InputStream inputStream => inputStream,
            int or long or double or decimal or float or bool => Convert.ToString(input, System.Globalization.CultureInfo.InvariantCulture),
            _ => throw new InvalidArgumentException($"{caller} only accepts strings, byte[], Stream, InputStream, or scalar values.")
        };
    }
}
