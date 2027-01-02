using System.Globalization;
using Orchestra.Component.Validator.Exception;
using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed class RangeValidator : ConstraintValidator<Range>
{
    public override void Validate(object? value, Range constraint)
    {
        var hasMin = !double.IsNaN(constraint.Min);
        var hasMax = !double.IsNaN(constraint.Max);

        if (!hasMin && !hasMax)
            throw new ConstraintDefinitionException("Either 'Min' or 'Max' must be given for the Range constraint.");

        if (hasMin && hasMax && constraint.Min > constraint.Max)
            throw new ConstraintDefinitionException($"'Min' ({constraint.Min}) cannot be greater than 'Max' ({constraint.Max}).");

        if (value is null)
            return;

        if (!TryConvertToDouble(value, out var numericValue))
            throw new UnexpectedTypeException(value, "numeric");

        if (hasMin && hasMax && (numericValue < constraint.Min || numericValue > constraint.Max))
        {
            Context.BuildViolation(constraint.NotInRangeMessage)
                .SetParameter("{{ value }}", FormatValue(value))
                .SetParameter("{{ min }}", constraint.Min.ToString(CultureInfo.InvariantCulture))
                .SetParameter("{{ max }}", constraint.Max.ToString(CultureInfo.InvariantCulture))
                .SetCode(Range.NotInRangeError)
                .AddViolation();
            return;
        }

        if (hasMax && numericValue > constraint.Max)
        {
            Context.BuildViolation(constraint.MaxMessage)
                .SetParameter("{{ value }}", FormatValue(value))
                .SetParameter("{{ limit }}", constraint.Max.ToString(CultureInfo.InvariantCulture))
                .SetCode(Range.TooHighError)
                .AddViolation();
            return;
        }

        if (hasMin && numericValue < constraint.Min)
        {
            Context.BuildViolation(constraint.MinMessage)
                .SetParameter("{{ value }}", FormatValue(value))
                .SetParameter("{{ limit }}", constraint.Min.ToString(CultureInfo.InvariantCulture))
                .SetCode(Range.TooLowError)
                .AddViolation();
        }
    }

    private static bool TryConvertToDouble(object value, out double result)
    {
        switch (value)
        {
            case byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal:
                result = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                return true;
            default:
                result = 0;
                return false;
        }
    }
}
