using System.Collections;
using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed class NotBlankValidator : ConstraintValidator<NotBlank>
{
    public override void Validate(object? value, NotBlank constraint)
    {
        if (constraint.AllowNull && value is null)
            return;

        var isBlank = value switch
        {
            null => true,
            string s => string.IsNullOrWhiteSpace(s),
            ICollection c => c.Count == 0,
            IEnumerable e => !e.GetEnumerator().MoveNext(),
            _ => false
        };

        if (isBlank)
        {
            Context.BuildViolation(constraint.Message)
                .SetParameter("{{ value }}", FormatValue(value))
                .SetCode(NotBlank.IsBlankError)
                .AddViolation();
        }
    }
}