using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class Uuid : Constraint
{
    public const string InvalidCharactersError = "5d74b76e-12d1-4a7d-b9b2-6c7f6f6a6b11";
    public const string InvalidVersionError = "6d74b76e-12d1-4a7d-b9b2-6c7f6f6a6b12";

    public int[] Versions { get; set; } = [1, 2, 3, 4, 5, 6, 7, 8];

    public string Message { get; set; } = "This is not a valid UUID.";

    public override Type ValidatedBy => typeof(UuidValidator);
}