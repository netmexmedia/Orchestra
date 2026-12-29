using Orchestra.Component.Validator.Exception;
using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed class UuidValidator : ConstraintValidator<Uuid>
{
    public override void Validate(object? value, Uuid constraint)
    {
        if (value is null)
            return;

        if (value is not string raw)
            throw new UnexpectedTypeException(value, nameof(String));

        if (raw.Length == 0)
            return;

        if (!Guid.TryParseExact(raw, "D", out var guid))
        {
            Context.BuildViolation(constraint.Message)
                .SetParameter("{{ value }}", FormatValue(raw))
                .SetCode(Uuid.InvalidCharactersError)
                .AddViolation();
            return;
        }

        if (constraint.Versions.Length > 0)
        {
            var version = (guid.ToByteArray()[7] >> 4) & 0x0F;
            if (!constraint.Versions.Contains(version))
            {
                Context.BuildViolation(constraint.Message)
                    .SetParameter("{{ value }}", FormatValue(raw))
                    .SetCode(Uuid.InvalidVersionError)
                    .AddViolation();
            }
        }
    }
}