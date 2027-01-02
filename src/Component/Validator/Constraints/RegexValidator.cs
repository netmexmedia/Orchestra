using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Orchestra.Component.Validator.Exception;
using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed class RegexValidator : ConstraintValidator<Regex>
{
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);
    private static readonly ConcurrentDictionary<(string Pattern, RegexOptions Options), System.Text.RegularExpressions.Regex> Cache = new();

    public override void Validate(object? value, Regex constraint)
    {
        if (value is null)
            return;

        if (value is not string str)
            throw new UnexpectedTypeException(value, nameof(String));

        if (str.Length == 0)
            return;

        if (string.IsNullOrEmpty(constraint.Pattern))
            throw new ConstraintDefinitionException("The 'Pattern' option must be specified for the Regex constraint.");

        System.Text.RegularExpressions.Regex compiled;
        try
        {
            var effectiveOptions = constraint.Options | RegexOptions.CultureInvariant;
            compiled = Cache.GetOrAdd((constraint.Pattern, effectiveOptions), static key =>
                new System.Text.RegularExpressions.Regex(key.Pattern, key.Options, MatchTimeout));
        }
        catch (ArgumentException ex)
        {
            throw new ConstraintDefinitionException($"Invalid regular expression pattern \"{constraint.Pattern}\": {ex.Message}", ex);
        }

        bool isMatch;
        try
        {
            isMatch = compiled.IsMatch(str);
        }
        catch (RegexMatchTimeoutException)
        {
            isMatch = false;
        }

        if (constraint.Match != isMatch)
        {
            Context.BuildViolation(constraint.Message)
                .SetParameter("{{ value }}", FormatValue(str))
                .SetParameter("{{ pattern }}", constraint.Pattern)
                .SetCode(Regex.RegexFailedError)
                .AddViolation();
        }
    }
}
