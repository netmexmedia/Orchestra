using Orchestra.Component.Validator.Exception;
using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed class LengthValidator : ConstraintValidator<Length>
{
    public override void Validate(object? value, Length constraint)
    {
        if (constraint.Min < 0 && constraint.Max < 0)
            throw new ConstraintDefinitionException("Either 'Min' or 'Max' must be given for the Length constraint.");

        if (constraint.Min >= 0 && constraint.Max >= 0 && constraint.Min > constraint.Max)
            throw new ConstraintDefinitionException($"'Min' ({constraint.Min}) cannot be greater than 'Max' ({constraint.Max}).");

        if (value is null)
            return;

        if (value is not string str)
            throw new UnexpectedTypeException(value, nameof(String));

        if (str.Length == 0)
            return;

        var length = str.Length;

        if (constraint.Max >= 0 && length > constraint.Max)
        {
            var template = constraint.Min == constraint.Max ? constraint.ExactMessage : constraint.MaxMessage;
            Context.BuildViolation(SelectPlural(template, constraint.Max))
                .SetParameter("{{ value }}", FormatValue(str))
                .SetParameter("{{ limit }}", constraint.Max)
                .SetCode(Length.TooLongError)
                .AddViolation();
            return;
        }

        if (constraint.Min >= 0 && length < constraint.Min)
        {
            var template = constraint.Min == constraint.Max ? constraint.ExactMessage : constraint.MinMessage;
            Context.BuildViolation(SelectPlural(template, constraint.Min))
                .SetParameter("{{ value }}", FormatValue(str))
                .SetParameter("{{ limit }}", constraint.Min)
                .SetCode(Length.TooShortError)
                .AddViolation();
        }
    }

    private static string SelectPlural(string message, int count)
    {
        var parts = message.Split('|');
        return parts.Length == 2 ? (count == 1 ? parts[0] : parts[1]) : message;
    }
}
