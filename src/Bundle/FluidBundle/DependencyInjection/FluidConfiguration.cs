using Orchestra.Component.Config.Definition;
using Orchestra.Contracts.Config;

namespace Orchestra.Bundle.FluidBundle.DependencyInjection;

public sealed class FluidConfiguration : IConfiguration
{
    public ITreeBuilder GetConfigTreeBuilder()
    {
        var treeBuilder = new TreeBuilder(FluidParameters.Alias);

        treeBuilder.RootNode
            .IgnoreExtraKeys(remove: false)
            .Children()
                .ScalarNode(FluidParameters.DefaultPathConfigKey).DefaultValue(FluidParameters.DefaultTemplatesDir).End()
            .End();

        return treeBuilder;
    }
}