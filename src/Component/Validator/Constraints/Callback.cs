using Orchestra.Contracts.Validator;
using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class Callback : Constraint
{
    public string? CallbackMethod { get; init; }

    public Action<object?, IExecutionContext>? CallbackAction { get; init; }

    public Callback()
    {
    }

    public Callback(string callbackMethod)
    {
        CallbackMethod = callbackMethod;
    }

    public Callback(Action<object?, IExecutionContext> callbackAction)
    {
        CallbackAction = callbackAction;
    }

    public override Type ValidatedBy => typeof(CallbackValidator);
}