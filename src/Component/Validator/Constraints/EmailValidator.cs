using System.Net.Mail;
using System.Text.RegularExpressions;
using Orchestra.Component.Validator.Exception;
using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed partial class EmailValidator : ConstraintValidator<Email>
{
    [GeneratedRegex(@"^.+\@\S+\.\S+$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial System.Text.RegularExpressions.Regex LooseRegex();

    [GeneratedRegex(@"^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)+$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial System.Text.RegularExpressions.Regex Html5Regex();

    public override void Validate(object? value, Email constraint)
    {
        if (value is null)
            return;

        if (value is not string email)
            throw new UnexpectedTypeException(value, nameof(String));

        if (email.Length == 0)
            return;

        var isValid = constraint.Mode switch
        {
            EmailValidationMode.Loose => LooseRegex().IsMatch(email),
            EmailValidationMode.Html5 => Html5Regex().IsMatch(email),
            EmailValidationMode.Strict => Html5Regex().IsMatch(email) && MailAddress.TryCreate(email, out var addr) && addr.Address == email,
            _ => Html5Regex().IsMatch(email)
        };

        if (!isValid)
        {
            Context.BuildViolation(constraint.Message)
                .SetParameter("{{ value }}", FormatValue(email))
                .SetCode(Email.InvalidFormatError)
                .AddViolation();
        }
    }
}