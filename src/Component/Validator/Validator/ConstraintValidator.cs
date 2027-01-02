using Orchestra.Component.Validator.Exception;
using Orchestra.Contracts.Validator;
using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Validator;

public abstract class ConstraintValidator : IConstraintValidator
{
    protected IExecutionContext Context { get; private set; } = null!;

    public void Initialize(IExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        Context = context;
    }

    public abstract void Validate(object? value, Constraint constraint);

    protected static string FormatValue(object? value) => value switch
    {
        null => "null",
        string s => $"\"{s}\"",
        bool b => b ? "true" : "false",
        _ => value.ToString() ?? string.Empty
    };
}

public abstract class ConstraintValidator<TConstraint> : ConstraintValidator
    where TConstraint : Constraint
{
    public sealed override void Validate(object? value, Constraint constraint)
    {
        if (constraint is not TConstraint typedConstraint)
            throw new UnexpectedTypeException(constraint, typeof(TConstraint).Name);

        Validate(value, typedConstraint);
    }

    public abstract void Validate(object? value, TConstraint constraint);
}