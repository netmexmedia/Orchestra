using System.Collections;
using Orchestra.Component.Validator.Context;
using Orchestra.Component.Validator.Exception;
using Orchestra.Component.Validator.Mapping;
using Orchestra.Contracts.Validator;
using Orchestra.Contracts.Validator.Attribute;
using Orchestra.Contracts.Validator.Exception;
using ExecutionContext = Orchestra.Component.Validator.Context.ExecutionContext;

namespace Orchestra.Component.Validator.Validator;

public sealed class RecursiveValidator(
    IConstraintValidatorFactory? validatorFactory = null,
    IMetadataFactory? metadataFactory = null) : IValidator
{
    private readonly IConstraintValidatorFactory _validatorFactory = validatorFactory ?? new ConstraintValidatorFactory();
    private readonly IMetadataFactory _metadataFactory = metadataFactory ?? new LazyLoadingMetadataFactory();

    public IReadOnlyList<ConstraintViolation> Validate(object target)
        => Validate(target, groups: null);

    public IReadOnlyList<ConstraintViolation> Validate(object target, IEnumerable<string>? groups)
    {
        ArgumentNullException.ThrowIfNull(target);

        var context = new ExecutionContext(target);
        foreach (var group in ResolveGroups(groups))
        {
            ValidateObject(target, string.Empty, group, context);
        }

        return context.Violations;
    }

    public IReadOnlyList<ConstraintViolation> Validate(object target, GroupSequence sequence)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(sequence);

        var context = new ExecutionContext(target);
        foreach (var group in sequence.Groups)
        {
            ValidateObject(target, string.Empty, group, context);
            if (context.Violations.Count > 0)
                break;
        }

        return context.Violations;
    }

    public IReadOnlyList<ConstraintViolation> ValidateProperty(object target, string propertyName, IEnumerable<string>? groups = null)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentException.ThrowIfNullOrEmpty(propertyName);

        var metadata = _metadataFactory.GetMetadataFor(target.GetType());
        if (!metadata.Properties.TryGetValue(propertyName, out var propMeta))
            throw new NoSuchMetadataException($"Property \"{propertyName}\" does not exist on \"{target.GetType().Name}\".");

        var context = new ExecutionContext(target);
        var value = propMeta.GetValue(target);

        foreach (var group in ResolveGroups(groups))
        {
            ValidatePropertyInternal(target, propMeta, value, propMeta.CamelCaseName, group, context);
        }

        return context.Violations;
    }

    public IReadOnlyList<ConstraintViolation> ValidatePropertyValue(Type targetType, string propertyName, object? value, IEnumerable<string>? groups = null)
    {
        ArgumentNullException.ThrowIfNull(targetType);
        ArgumentException.ThrowIfNullOrEmpty(propertyName);

        var metadata = _metadataFactory.GetMetadataFor(targetType);
        if (!metadata.Properties.TryGetValue(propertyName, out var propMeta))
            throw new NoSuchMetadataException($"Property \"{propertyName}\" does not exist on \"{targetType.Name}\".");

        var context = new ExecutionContext(null);
        foreach (var group in ResolveGroups(groups))
        {
            ValidatePropertyInternal(null, propMeta, value, propMeta.CamelCaseName, group, context);
        }

        return context.Violations;
    }

    public IReadOnlyList<ConstraintViolation> ValidateValue(object? value, IEnumerable<Constraint> constraints, IEnumerable<string>? groups = null)
    {
        ArgumentNullException.ThrowIfNull(constraints);

        var context = new ExecutionContext(value);
        var constraintList = constraints.ToList();

        foreach (var group in ResolveGroups(groups))
        {
            context.SetGroup(group);
            context.SetNode(value, null, string.Empty);

            foreach (var constraint in constraintList)
            {
                if (AppliesToGroup(constraint, group))
                    InvokeValidator(value, constraint, context);
            }
        }

        return context.Violations;
    }

    public void ValidateAndThrow(object target, IEnumerable<string>? groups = null)
    {
        var violations = Validate(target, groups);
        if (violations.Count > 0)
            throw new ValidationFailedException(violations);
    }

    private void ValidateObject(object instance, string currentPath, string group, ExecutionContext context)
    {
        if (!context.MarkObjectValidated(instance, group))
            return;

        var metadata = _metadataFactory.GetMetadataFor(instance.GetType());
        context.SetGroup(group);
        context.SetNode(instance, instance, currentPath);

        foreach (var constraint in metadata.Constraints)
        {
            if (AppliesToGroup(constraint, group))
                InvokeValidator(instance, constraint, context);
        }

        foreach (var propMeta in metadata.Properties.Values)
        {
            var propPath = PropertyPath.Append(currentPath, propMeta.CamelCaseName);
            var propValue = propMeta.GetValue(instance);
            ValidatePropertyInternal(instance, propMeta, propValue, propPath, group, context);
        }
    }

    private void ValidatePropertyInternal(object? owner, PropertyMetadata propMeta, object? value, string propPath, string group, ExecutionContext context)
    {
        context.SetGroup(group);
        context.SetNode(value, owner, propPath);

        foreach (var constraint in propMeta.Constraints)
        {
            if (AppliesToGroup(constraint, group))
                InvokeValidator(value, constraint, context);
        }

        if (propMeta.ValidConstraint is { } valid && value is not null && AppliesToGroup(valid, group))
        {
            if (valid.Traverse && value is IEnumerable enumerable and not string)
            {
                var index = 0;
                foreach (var element in enumerable)
                {
                    if (element is not null)
                        ValidateObject(element, PropertyPath.Append(propPath, $"[{index}]"), group, context);

                    index++;
                }
            }
            else
            {
                ValidateObject(value, propPath, group, context);
            }
        }
    }

    private void InvokeValidator(object? value, Constraint constraint, ExecutionContext context)
    {
        var validator = _validatorFactory.GetInstance(constraint);
        validator.Initialize(context);
        validator.Validate(value, constraint);
    }

    private static bool AppliesToGroup(Constraint constraint, string group)
        => constraint.Groups.Contains(group, StringComparer.Ordinal);

    private static IReadOnlyList<string> ResolveGroups(IEnumerable<string>? groups)
    {
        if (groups is null)
            return [Constraint.DefaultGroup];

        var list = groups.ToList();
        return list.Count == 0 ? [Constraint.DefaultGroup] : list;
    }
}
