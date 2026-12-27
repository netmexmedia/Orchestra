using Orchestra.Component.Config.Definition;
using Orchestra.Contracts.Config;

namespace Orchestra.Bundle.MakerBundle.DependencyInjection;

public sealed class MakerConfiguration : IConfiguration
{
    public ITreeBuilder GetConfigTreeBuilder()
    {
        var treeBuilder = new TreeBuilder(MakerParameters.Alias);

        treeBuilder.RootNode
            .IgnoreExtraKeys(remove: false)
            .Children()
                .ScalarNode(MakerParameters.RootNamespaceConfigKey).DefaultValue(null).End()
                .ScalarNode(MakerParameters.SrcDirConfigKey).DefaultValue(null).End()
                .ScalarNode(MakerParameters.TemplatesDirConfigKey).DefaultValue(MakerParameters.DefaultTemplatesDir).End()
                .ScalarNode(MakerParameters.MigrationsDirConfigKey).DefaultValue(null).End()
            .End();

        return treeBuilder;
    }
}