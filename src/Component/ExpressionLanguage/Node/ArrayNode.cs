using System.Text.Json.Serialization;
using Orchestra.Contracts.ExpressionLanguage;

namespace Orchestra.Component.ExpressionLanguage.Node;

public record ArrayElement(Node Key, Node Value);

public class ArrayNode : Node
{
    private readonly List<ArrayElement> _elements = [];
    private int _nextIndex = -1;

    public IReadOnlyList<ArrayElement> Elements => _elements;

    public ArrayNode()
    {
    }

    [JsonConstructor]
    public ArrayNode(IReadOnlyList<ArrayElement>? elements)
    {
        if (elements is not null)
        {
            foreach (var element in elements)
                AddElement(element.Value, element.Key);
        }
    }

    public void AddElement(Node value, Node? key = null)
    {
        if (key is null)
        {
            key = new ConstantNode((decimal)(++_nextIndex));
        }
        else if (key is ConstantNode { Value: decimal d } && d == Math.Truncate(d) && d > _nextIndex)
        {
            _nextIndex = (int)d;
        }

        _elements.Add(new ArrayElement(key, value));
    }

    public override object? Evaluate(
        IReadOnlyDictionary<string, ExpressionFunction> functions,
        IReadOnlyDictionary<string, object?> values)
    {
        if (IsSequentialList())
        {
            var list = new List<object?>(_elements.Count);
            foreach (var element in _elements)
                list.Add(element.Value.Evaluate(functions, values));
            return list;
        }

        var dict = new Dictionary<object, object?>();
        foreach (var element in _elements)
        {
            var k = element.Key.Evaluate(functions, values) ?? string.Empty;
            dict[k] = element.Value.Evaluate(functions, values);
        }

        return dict;
    }

    public override void Compile(Compiler compiler)
        => CompileArguments(compiler, withBrackets: true);

    protected void CompileArguments(Compiler compiler, bool withBrackets)
    {
        if (withBrackets)
            compiler.Raw("[");

        var first = true;
        foreach (var element in _elements)
        {
            if (!first)
                compiler.Raw(", ");
            first = false;

            if (withBrackets && !IsSequentialList())
            {
                compiler.Compile(element.Key).Raw(": ");
            }

            compiler.Compile(element.Value);
        }

        if (withBrackets)
            compiler.Raw("]");
    }

    private bool IsSequentialList()
    {
        for (var i = 0; i < _elements.Count; i++)
        {
            if (_elements[i].Key is not ConstantNode { Value: decimal d } || d != i)
                return false;
        }
        return true;
    }
}
