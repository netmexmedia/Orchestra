using System.Reflection;
using Orchestra.Component.Validator.Exception;
using Orchestra.Component.Validator.Validator;

namespace Orchestra.Component.Validator.Constraints;

public sealed class CallbackValidator : ConstraintValidator<Callback>
{
    public override void Validate(object? value, Callback constraint)
    {
        if (constraint.CallbackAction is not null)
        {
            constraint.CallbackAction(value, Context);
            return;
        }

        if (string.IsNullOrWhiteSpace(constraint.CallbackMethod))
            return;

        var target = Context.Object ?? Context.Root;
        if (target is null)
            return;

        var type = target.GetType();
        var method = type.GetMethod(
                         constraint.CallbackMethod,
                         BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                         binder: null,
                         types: [typeof(object), typeof(Contracts.Validator.IExecutionContext)],
                         modifiers: null)
                     ?? type.GetMethod(
                         constraint.CallbackMethod,
                         BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                         binder: null,
                         types: [typeof(Contracts.Validator.IExecutionContext)],
                         modifiers: null);

        if (method is null)
            throw new ConstraintDefinitionException($"Callback method \"{constraint.CallbackMethod}\" was not found on \"{type.FullName}\".");

        var instance = method.IsStatic ? null : target;
        var args = method.GetParameters().Length == 2
            ? new object?[] { value, Context }
            : [Context];

        method.Invoke(instance, args);
    }
}