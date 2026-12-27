using Orchestra.Contracts.Config;

namespace Orchestra.Component.Config.Definition;

public sealed class TreeBuilder : ITreeBuilder
{
    public string RootName { get; }
    public ArrayNodeDefinition RootNode { get; }

    public TreeBuilder(string rootName)
    {
        RootName = rootName;
        RootNode = new ArrayNodeDefinition(rootName);
    }

    public ArrayNodeDefinition BuildTree() => RootNode;
}