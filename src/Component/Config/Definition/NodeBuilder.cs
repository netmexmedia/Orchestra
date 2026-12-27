namespace Orchestra.Component.Config.Definition;

public sealed class NodeBuilder(ArrayNodeDefinition parent)
{
    public ArrayNodeDefinition ArrayNode(string name)
        => Add(new ArrayNodeDefinition(name, parent));

    public ScalarNodeDefinition ScalarNode(string name)
        => Add(new ScalarNodeDefinition(name, parent));

    public IntegerNodeDefinition IntegerNode(string name)
        => Add(new IntegerNodeDefinition(name, parent));

    public BooleanNodeDefinition BooleanNode(string name)
        => Add(new BooleanNodeDefinition(name, parent));

    public FloatNodeDefinition FloatNode(string name)
        => Add(new FloatNodeDefinition(name, parent));

    public EnumNodeDefinition EnumNode(string name)
        => Add(new EnumNodeDefinition(name, parent));

    public VariableNodeDefinition VariableNode(string name)
        => Add(new VariableNodeDefinition(name, parent));

    public ArrayNodeDefinition End() => parent;

    private T Add<T>(T node) where T : NodeDefinition
    {
        node.OwnerBuilder = this;
        parent.RegisterChild(node);
        return node;
    }
}