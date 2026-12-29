using System.Collections;
using Orchestra.Component.Validator.Exception;
using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed class ChoiceValidator : ConstraintValidator<Choice>
{
    public override void Validate(object? value, Choice constraint)
    {
        if (value is null)
            return;

        if (constraint.Choices.Count == 0)
            throw new ConstraintDefinitionException("The 'Choices' option must be specified for the Choice constraint.");

        if (constraint.Multiple)
        {
            if (value is not IEnumerable items || value is string)
                throw new UnexpectedTypeException(value, nameof(IEnumerable));

            var count = 0;
            foreach (var item in items)
            {
                count++;
                if (!ContainsChoice(constraint.Choices, item))
                {
                    Context.BuildViolation(constraint.Message)
                        .SetParameter("{{ value }}", FormatValue(item))
                        .SetCode(Choice.NoSuchChoiceError)
                        .AddViolation();
                }
            }

            if (constraint.Min >= 0 && count < constraint.Min)
            {
                Context.BuildViolation(SelectPlural(constraint.MinMessage, constraint.Min))
                    .SetParameter("{{ limit }}", constraint.Min)
                    .SetCode(Choice.TooFewChoicesError)
                    .AddViolation();
            }

            if (constraint.Max >= 0 && count > constraint.Max)
            {
                Context.BuildViolation(SelectPlural(constraint.MaxMessage, constraint.Max))
                    .SetParameter("{{ limit }}", constraint.Max)
                    .SetCode(Choice.TooManyChoicesError)
                    .AddViolation();
            }

            return;
        }

        if (!ContainsChoice(constraint.Choices, value))
        {
            Context.BuildViolation(constraint.Message)
                .SetParameter("{{ value }}", FormatValue(value))
                .SetCode(Choice.NoSuchChoiceError)
                .AddViolation();
        }
    }

    private static bool ContainsChoice(IReadOnlyList<object> choices, object? candidate)
    {
        foreach (var choice in choices)
        {
            if (ComparisonHelper.AreEqual(choice, candidate))
                return true;
        }

        return false;
    }

    private static string SelectPlural(string message, int count)
    {
        var parts = message.Split('|');
        return parts.Length == 2 ? (count == 1 ? parts[0] : parts[1]) : message;
    }
}
