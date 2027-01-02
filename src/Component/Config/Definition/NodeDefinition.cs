using System.Globalization;
using Orchestra.Component.Config.Exception;

namespace Orchestra.Component.Config.Definition;

public abstract class NodeDefinition(string name, NodeDefinition? parent = null)
{
    private readonly List<Func<object?, object?>> _beforeNormalization = [];
    private readonly List<ValidationRule> _validationRules = [];

    public string Name { get; } = name;
    public NodeDefinition? Parent { get; } = parent;
    public bool Required { get; private set; }
    public bool NotEmpty { get; private set; }
    public bool HasDefaultValue { get; private set; }
    public object? Default { get; private set; }
    public string? Description { get; private set; }
    public object? ExampleValue { get; private set; }

    protected bool HasNullReplacement { get; private set; }
    protected object? NullReplacement { get; private set; }
    protected bool HasTrueReplacement { get; private set; }
    protected object? TrueReplacement { get; private set; }
    protected bool HasFalseReplacement { get; private set; }
    protected object? FalseReplacement { get; private set; }

    internal NodeBuilder? OwnerBuilder { get; set; }

    public NodeDefinition IsRequired()
    {
        Required = true;
        return this;
    }

    public NodeDefinition CannotBeEmpty()
    {
        NotEmpty = true;
        return this;
    }

    public NodeDefinition DefaultValue(object? value)
    {
        HasDefaultValue = true;
        Default = value;
        return this;
    }

    public NodeDefinition Info(string description)
    {
        Description = description;
        return this;
    }

    public NodeDefinition Example(object? example)
    {
        ExampleValue = example;
        return this;
    }

    public NodeDefinition TreatNullLike(object? value)
    {
        HasNullReplacement = true;
        NullReplacement = value;
        return this;
    }

    public NodeDefinition TreatTrueLike(object? value)
    {
        HasTrueReplacement = true;
        TrueReplacement = value;
        return this;
    }

    public NodeDefinition TreatFalseLike(object? value)
    {
        HasFalseReplacement = true;
        FalseReplacement = value;
        return this;
    }

    public NodeDefinition BeforeNormalization(Func<object?, object?> normalizer)
    {
        _beforeNormalization.Add(normalizer);
        return this;
    }

    public NodeDefinition Validate(Func<object?, object?> validator)
    {
        _validationRules.Add(new ValidationRule(_ => false, validator, null));
        return this;
    }

    public NodeDefinition IfTrue(Func<object?, bool> predicate, string message)
    {
        _validationRules.Add(new ValidationRule(predicate, null, message));
        return this;
    }

    public NodeDefinition IfNull(string message)
    {
        _validationRules.Add(new ValidationRule(v => v is null, null, message));
        return this;
    }

    public NodeBuilder End()
    {
        return OwnerBuilder
               ?? throw new InvalidConfigurationException(Name, $"Node \"{Name}\" has no parent NodeBuilder.");
    }

    public ArrayNodeDefinition EndPrototype()
    {
        return Parent as ArrayNodeDefinition
               ?? throw new InvalidConfigurationException(Name, $"Node \"{Name}\" is not a prototype of an ArrayNodeDefinition.");
    }

    internal virtual object? PreNormalize(object? value, string path)
    {
        var current = ApplySpecialValueReplacements(value);
        foreach (var normalizer in _beforeNormalization)
        {
            current = normalizer(current);
        }

        return current;
    }

    internal abstract object? Merge(object? left, object? right, string path);

    internal abstract object? FinalizeValue(object? value, bool hasValue, string path);

    protected object? ApplySpecialValueReplacements(object? value)
    {
        if (value is null && HasNullReplacement)
            return NullReplacement;

        if (value is true && HasTrueReplacement)
            return TrueReplacement;

        if (value is false && HasFalseReplacement)
            return FalseReplacement;

        return value;
    }

    protected object? ApplyValidationRules(object? value, string path)
    {
        var current = value;
        foreach (var rule in _validationRules)
        {
            if (rule.Transform is not null)
            {
                current = rule.Transform(current);
            }
            else if (rule.Predicate(current))
            {
                throw new InvalidConfigurationException(path, rule.ErrorMessage ?? "Validation failed.");
            }
        }

        return current;
    }

    protected static object? ResolveScalarEnvString(object? value)
    {
        if (value is not string str)
            return value;

        if (!str.StartsWith(ConfigKeys.EnvPlaceholderPrefix, StringComparison.Ordinal) ||
            !str.EndsWith(ConfigKeys.EnvPlaceholderSuffix, StringComparison.Ordinal))
        {
            return str;
        }

        return ConfigurationTree.ResolvePlaceholders(str);
    }

    protected static object? ResolveTypedEnv(object? value)
    {
        var resolved = ResolveScalarEnvString(value);
        if (resolved is not string str || string.IsNullOrEmpty(str))
            return resolved;

        if (bool.TryParse(str, out var b))
            return b;

        if (int.TryParse(str, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i))
            return i;

        if (double.TryParse(str, NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
            return d;

        return str;
    }
}
