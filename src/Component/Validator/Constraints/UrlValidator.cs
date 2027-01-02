using Orchestra.Component.Validator.Exception;
using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed class UrlValidator : ConstraintValidator<Url>
{
    public override void Validate(object? value, Url constraint)
    {
        if (value is null)
            return;

        if (value is not string url)
            throw new UnexpectedTypeException(value, nameof(String));

        if (url.Length == 0)
            return;

        var isValid = Uri.TryCreate(url, UriKind.Absolute, out var uri)
                      && !string.IsNullOrWhiteSpace(uri.Host)
                      && (constraint.Protocols.Length == 0 || constraint.Protocols.Any(p =>
                          string.Equals(uri.Scheme, p, StringComparison.OrdinalIgnoreCase)));

        if (!isValid)
        {
            Context.BuildViolation(constraint.Message)
                .SetParameter("{{ value }}", FormatValue(url))
                .SetCode(Url.InvalidUrlError)
                .AddViolation();
        }
    }
}