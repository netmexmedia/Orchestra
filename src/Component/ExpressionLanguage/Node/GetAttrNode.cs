using System.Text.Json.Serialization;
using Orchestra.Component.ExpressionLanguage.Exception;
using Orchestra.Contracts.ExpressionLanguage;

namespace Orchestra.Component.ExpressionLanguage.Node;

public enum GetAttrType
{
    PropertyCall = 1,
    MethodCall = 2,
    ArrayCall = 3
}

public sealed class GetAttrNode : Node
{
    public Node Target { get; }
    public Node Attribute { get; }
    public ArgumentsNode Arguments { get; }
    public GetAttrType AccessType { get; }
    public bool IsNullSafe { get; }

    [JsonConstructor]
    public GetAttrNode(
        Node target,
        Node attribute,
        ArgumentsNode arguments,
        GetAttrType accessType,
        bool isNullSafe = false)
        : base(
            nodes: new Dictionary<string, Node>
            {
                ["node"] = target,
                ["attribute"] = attribute,
                ["arguments"] = arguments
            },
            attributes: new Dictionary<string, object?>
            {
                ["type"] = accessType,
                ["is_null_safe"] = isNullSafe
            })
    {
        Target = target;
        Attribute = attribute;
        Arguments = arguments;
        AccessType = accessType;
        IsNullSafe = isNullSafe;
    }

    public override object? Evaluate(
        IReadOnlyDictionary<string, ExpressionFunction> functions,
        IReadOnlyDictionary<string, object?> values)
    {
        var target = Target.Evaluate(functions, values);
        if (target is null)
        {
            if (IsNullSafe)
                return null;

            return AccessType switch
            {
                GetAttrType.PropertyCall or GetAttrType.ArrayCall => null,
                GetAttrType.MethodCall => throw new ExpressionLanguageException(
                    $"Cannot invoke method \"{(Attribute as ConstantNode)?.Value}\" on a null target."),
                _ => null
            };
        }

        switch (AccessType)
        {
            case GetAttrType.PropertyCall:
            {
                var memberName = Attribute.Evaluate(functions, values)?.ToString()
                    ?? throw new ExpressionLanguageException("Property access requires a non-null member name.");
                return ExpressionRuntime.GetPropertyOrField(target, memberName);
            }

            case GetAttrType.MethodCall:
            {
                var methodName = Attribute.Evaluate(functions, values)?.ToString()
                    ?? throw new ExpressionLanguageException("Method call requires a non-null method name.");
                var args = new object?[Arguments.Elements.Count];
                for (var i = 0; i < Arguments.Elements.Count; i++)
                    args[i] = Arguments.Elements[i].Value.Evaluate(functions, values);

                return ExpressionRuntime.InvokeMethod(target, methodName, args);
            }

            case GetAttrType.ArrayCall:
            {
                var index = Attribute.Evaluate(functions, values);
                return ExpressionRuntime.GetIndex(target, index);
            }

            default:
                throw new ExpressionLanguageException($"Unknown member access type \"{AccessType}\".");
        }
    }

    public override void Compile(Compiler compiler)
    {
        var nullSafe = IsNullSafe ? "?" : string.Empty;
        switch (AccessType)
        {
            case GetAttrType.PropertyCall:
                compiler
                    .Compile(Target)
                    .Raw($"{nullSafe}.")
                    .Raw((Attribute as ConstantNode)?.Value?.ToString() ?? string.Empty);
                break;

            case GetAttrType.MethodCall:
                compiler
                    .Compile(Target)
                    .Raw($"{nullSafe}.")
                    .Raw((Attribute as ConstantNode)?.Value?.ToString() ?? string.Empty)
                    .Raw("(")
                    .Compile(Arguments)
                    .Raw(")");
                break;

            case GetAttrType.ArrayCall:
                compiler
                    .Compile(Target)
                    .Raw($"{nullSafe}[")
                    .Compile(Attribute)
                    .Raw("]");
                break;
        }
    }
}
