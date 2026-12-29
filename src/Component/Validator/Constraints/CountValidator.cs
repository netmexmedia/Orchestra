using System.Collections;
using Orchestra.Component.Validator.Exception;
using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed class CountValidator : ConstraintValidator<Count>
{
    public override void Validate(object? value, Count constraint)
    {
        if (value is null)
            return;

        if (constraint.Min < 0 && constraint.Max < 0)
            throw new ConstraintDefinitionException("Either 'Min' or 'Max' must be given for the Count constraint.");

        int count;
        if (value is ICollection collection)
        {
            count = collection.Count;
        }
        else if (value is IEnumerable enumerable and not string)
        {
            count = 0;
            foreach (var _ in enumerable)
                count++;
        }
        else
        {
            throw new UnexpectedTypeException(value, nameof(IEnumerable));
        }

        if (constraint.Max >= 0 && count > constraint.Max)
        {
            var template = constraint.Min == constraint.Max ? constraint.ExactMessage : constraint.MaxMessage;
            Context.BuildViolation(SelectPlural(template, constraint.Max))
                .SetParameter("{{ limit }}", constraint.Max)
                .SetCode(Count.TooManyError)
                .AddViolation();
            return;
        }

        if (constraint.Min >= 0 && count < constraint.Min)
        {
            var template = constraint.Min == constraint.Max ? constraint.ExactMessage : constraint.MinMessage;
            Context.BuildViolation(SelectPlural(template, constraint.Min))
                .SetParameter("{{ limit }}", constraint.Min)
                .SetCode(Count.TooFewError)
                .AddViolation();
        }
    }

    private static string SelectPlural(string message, int count)
    {
        var parts = message.Split('|');
        return parts.Length == 2 ? (count == 1 ? parts[0] : parts[1]) : message;
    }
}