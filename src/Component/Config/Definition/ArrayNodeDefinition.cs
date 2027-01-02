using Orchestra.Component.Config.Exception;

namespace Orchestra.Component.Config.Definition;

public class ArrayNodeDefinition : NodeDefinition
{
    private readonly Dictionary<string, NodeDefinition> _children = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<(string Singular, string Plural)> _xmlFixups = [];
    private NodeBuilder? _childrenBuilder;

    public ArrayNodeDefinition(string name, NodeDefinition? parent = null)
        : base(name, parent)
    {
    }

    public IReadOnlyDictionary<string, NodeDefinition> ChildDefinitions => _children;
    public NodeDefinition? PrototypeDefinition { get; private set; }
    public string? KeyAttribute { get; private set; }
    public bool RemoveKeyItem { get; private set; } = true;
    public bool IgnoreExtra { get; private set; }
    public bool RemoveExtra { get; private set; } = true;
    public bool AddDefaults { get; private set; }
    public bool AtLeastOneElement { get; private set; }
    public bool EnabledByDefault { get; private set; }
    public bool HasEnableToggle { get; private set; }

    public NodeBuilder Children()
    {
        _childrenBuilder ??= new NodeBuilder(this);
        return _childrenBuilder;
    }

    public ArrayNodeDefinition AddDefaultsIfNotSet()
    {
        AddDefaults = true;
        return this;
    }

    public ArrayNodeDefinition CanBeEnabled()
    {
        HasEnableToggle = true;
        EnabledByDefault = false;
        TreatFalseLike(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["enabled"] = false });
        TreatTrueLike(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["enabled"] = true });
        TreatNullLike(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["enabled"] = true });
        Children().BooleanNode("enabled").DefaultValue(false).End();
        return this;
    }

    public ArrayNodeDefinition CanBeDisabled()
    {
        HasEnableToggle = true;
        EnabledByDefault = true;
        AddDefaults = true;
        TreatFalseLike(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["enabled"] = false });
        TreatTrueLike(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["enabled"] = true });
        TreatNullLike(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["enabled"] = true });
        Children().BooleanNode("enabled").DefaultValue(true).End();
        return this;
    }

    public ArrayNodeDefinition RequiresAtLeastOneElement()
    {
        AtLeastOneElement = true;
        return this;
    }

    public ArrayNodeDefinition IgnoreExtraKeys(bool remove = true)
    {
        IgnoreExtra = true;
        RemoveExtra = remove;
        return this;
    }

    public ArrayNodeDefinition UseAttributeAsKey(string keyName, bool removeKeyItem = true)
    {
        KeyAttribute = keyName;
        RemoveKeyItem = removeKeyItem;
        return this;
    }

    public ArrayNodeDefinition FixXmlConfig(string singular, string? plural = null)
    {
        _xmlFixups.Add((singular, plural ?? $"{singular}s"));
        return this;
    }

    public NodeDefinition Prototype(string type) => type.ToLowerInvariant() switch
    {
        "scalar" => ScalarPrototype(),
        "integer" or "int" => IntegerPrototype(),
        "boolean" or "bool" => BooleanPrototype(),
        "float" or "double" => FloatPrototype(),
        "variable" => VariablePrototype(),
        "array" => ArrayPrototype(),
        _ => throw new InvalidConfigurationException(Name, $"Unsupported prototype type \"{type}\".")
    };

    public ScalarNodeDefinition ScalarPrototype()
    {
        var proto = new ScalarNodeDefinition("prototype", this);
        PrototypeDefinition = proto;
        return proto;
    }

    public IntegerNodeDefinition IntegerPrototype()
    {
        var proto = new IntegerNodeDefinition("prototype", this);
        PrototypeDefinition = proto;
        return proto;
    }

    public BooleanNodeDefinition BooleanPrototype()
    {
        var proto = new BooleanNodeDefinition("prototype", this);
        PrototypeDefinition = proto;
        return proto;
    }

    public FloatNodeDefinition FloatPrototype()
    {
        var proto = new FloatNodeDefinition("prototype", this);
        PrototypeDefinition = proto;
        return proto;
    }

    public VariableNodeDefinition VariablePrototype()
    {
        var proto = new VariableNodeDefinition("prototype", this);
        PrototypeDefinition = proto;
        return proto;
    }

    public ArrayNodeDefinition ArrayPrototype()
    {
        var proto = new ArrayNodeDefinition("prototype", this);
        PrototypeDefinition = proto;
        return proto;
    }

    internal void RegisterChild(NodeDefinition child)
    {
        _children[child.Name] = child;
    }

    internal override object? PreNormalize(object? value, string path)
    {
        value = base.PreNormalize(value, path);

        if (value is not IDictionary<string, object?> dict)
            return value;

        var normalized = new Dictionary<string, object?>(dict, StringComparer.OrdinalIgnoreCase);

        foreach (var (singular, plural) in _xmlFixups)
        {
            if (normalized.Remove(singular, out var singularValue) && !normalized.ContainsKey(plural))
            {
                normalized[plural] = singularValue is IList<object?> list
                    ? list
                    : new List<object?> { singularValue };
            }
        }

        if (_children.Count > 0)
        {
            foreach (var (key, childDef) in _children)
            {
                if (normalized.TryGetValue(key, out var childVal))
                {
                    normalized[key] = childDef.PreNormalize(childVal, $"{path}.{key}");
                }
            }
        }
        else if (PrototypeDefinition is not null)
        {
            foreach (var key in normalized.Keys.ToList())
            {
                normalized[key] = PrototypeDefinition.PreNormalize(normalized[key], $"{path}.{key}");
            }
        }

        return normalized;
    }

    internal override object? Merge(object? left, object? right, string path)
    {
        if (left is null)
            return right;

        if (right is null)
            return left;

        if (PrototypeDefinition is not null && KeyAttribute is not null)
        {
            var leftMap = ConvertToKeyedMap(left, path);
            var rightMap = ConvertToKeyedMap(right, path);

            foreach (var (key, rightItem) in rightMap)
            {
                if (leftMap.TryGetValue(key, out var leftItem))
                {
                    leftMap[key] = PrototypeDefinition.Merge(leftItem, rightItem, $"{path}.{key}");
                }
                else
                {
                    leftMap[key] = rightItem;
                }
            }

            return leftMap;
        }

        if (PrototypeDefinition is not null && left is IList<object?> leftList && right is IList<object?> rightList)
        {
            var combined = new List<object?>(leftList.Count + rightList.Count);
            combined.AddRange(leftList);
            combined.AddRange(rightList);
            return combined;
        }

        if (left is IDictionary<string, object?> leftDict && right is IDictionary<string, object?> rightDict)
        {
            var merged = new Dictionary<string, object?>(leftDict, StringComparer.OrdinalIgnoreCase);

            foreach (var (key, rightVal) in rightDict)
            {
                if (merged.TryGetValue(key, out var leftVal))
                {
                    if (_children.TryGetValue(key, out var childDef))
                    {
                        merged[key] = childDef.Merge(leftVal, rightVal, $"{path}.{key}");
                    }
                    else if (PrototypeDefinition is not null)
                    {
                        merged[key] = PrototypeDefinition.Merge(leftVal, rightVal, $"{path}.{key}");
                    }
                    else
                    {
                        merged[key] = rightVal;
                    }
                }
                else
                {
                    merged[key] = rightVal;
                }
            }

            return merged;
        }

        return right;
    }

    internal override object? FinalizeValue(object? value, bool hasValue, string path)
    {
        if (!hasValue)
        {
            if (Required)
                throw new InvalidConfigurationException(path, $"The child config \"{Name}\" must be configured.");

            if (!AddDefaults && !HasDefaultValue)
                return null;

            value = HasDefaultValue
                ? Default
                : new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        }

        value = ApplySpecialValueReplacements(value);

        if (value is null)
        {
            if (NotEmpty || AtLeastOneElement)
                throw new InvalidConfigurationException(path, $"The path \"{path}\" cannot contain an empty value.");

            return ApplyValidationRules(null, path);
        }

        if (PrototypeDefinition is not null && KeyAttribute is not null)
        {
            var keyed = ConvertToKeyedMap(value, path);
            var finalizedMap = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

            foreach (var (key, itemVal) in keyed)
            {
                finalizedMap[key] = PrototypeDefinition.FinalizeValue(itemVal, true, $"{path}.{key}");
            }

            if ((NotEmpty || AtLeastOneElement) && finalizedMap.Count == 0)
                throw new InvalidConfigurationException(path, $"The path \"{path}\" should have at least 1 element(s) defined.");

            return ApplyValidationRules(finalizedMap, path);
        }

        if (PrototypeDefinition is not null && value is IList<object?> list)
        {
            var finalizedList = new List<object?>(list.Count);
            for (var i = 0; i < list.Count; i++)
            {
                finalizedList.Add(PrototypeDefinition.FinalizeValue(list[i], true, $"{path}[{i}]"));
            }

            if ((NotEmpty || AtLeastOneElement) && finalizedList.Count == 0)
                throw new InvalidConfigurationException(path, $"The path \"{path}\" should have at least 1 element(s) defined.");

            return ApplyValidationRules(finalizedList, path);
        }

        if (value is not IDictionary<string, object?> dict)
            throw new InvalidConfigurationException(path, $"Expected array/map configuration, got {value.GetType().Name}.");

        if (PrototypeDefinition is not null && _children.Count == 0)
        {
            var finalizedProtoMap = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            foreach (var (key, itemVal) in dict)
            {
                finalizedProtoMap[key] = PrototypeDefinition.FinalizeValue(itemVal, true, $"{path}.{key}");
            }

            if ((NotEmpty || AtLeastOneElement) && finalizedProtoMap.Count == 0)
                throw new InvalidConfigurationException(path, $"The path \"{path}\" should have at least 1 element(s) defined.");

            return ApplyValidationRules(finalizedProtoMap, path);
        }

        if (!IgnoreExtra)
        {
            foreach (var key in dict.Keys)
            {
                if (!_children.ContainsKey(key))
                {
                    var available = string.Join(", ", _children.Keys.Select(k => $"\"{k}\""));
                    throw new InvalidConfigurationException(
                        path,
                        $"Unrecognized option \"{key}\" under \"{path}\". Available options are {available}.");
                }
            }
        }

        var result = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        if (IgnoreExtra && !RemoveExtra)
        {
            foreach (var (key, rawVal) in dict)
            {
                if (!_children.ContainsKey(key))
                    result[key] = rawVal;
            }
        }

        foreach (var (childName, childDef) in _children)
        {
            var childHasValue = dict.TryGetValue(childName, out var childVal);
            var finalizedChild = childDef.FinalizeValue(childVal, childHasValue, $"{path}.{childName}");

            if (childHasValue || finalizedChild is not null || childDef.HasDefaultValue)
            {
                result[childName] = finalizedChild;
            }
        }

        if ((NotEmpty || AtLeastOneElement) && result.Count == 0)
            throw new InvalidConfigurationException(path, $"The path \"{path}\" should have at least 1 element(s) defined.");

        return ApplyValidationRules(result, path);
    }

    private Dictionary<string, object?> ConvertToKeyedMap(object value, string path)
    {
        if (value is IDictionary<string, object?> existingMap)
        {
            var cloned = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            foreach (var (k, v) in existingMap)
            {
                if (RemoveKeyItem && v is IDictionary<string, object?> nestedDict && nestedDict.ContainsKey(KeyAttribute!))
                {
                    var nestedCopy = new Dictionary<string, object?>(nestedDict, StringComparer.OrdinalIgnoreCase);
                    nestedCopy.Remove(KeyAttribute!);
                    cloned[k] = nestedCopy;
                }
                else
                {
                    cloned[k] = v;
                }
            }
            return cloned;
        }

        if (value is not IList<object?> list)
            throw new InvalidConfigurationException(path, $"Expected list or map for keyed collection at \"{path}\".");

        var keyed = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i] is not IDictionary<string, object?> itemDict)
                throw new InvalidConfigurationException($"{path}[{i}]", "Expected map entry in keyed collection.");

            if (!itemDict.TryGetValue(KeyAttribute!, out var keyObj) || keyObj is null)
                throw new InvalidConfigurationException($"{path}[{i}]", $"Missing required key attribute \"{KeyAttribute}\".");

            var key = keyObj.ToString()!;
            var copy = new Dictionary<string, object?>(itemDict, StringComparer.OrdinalIgnoreCase);
            if (RemoveKeyItem)
                copy.Remove(KeyAttribute!);

            keyed[key] = copy;
        }

        return keyed;
    }
}
