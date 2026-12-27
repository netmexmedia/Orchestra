using Orchestra.Component.Config.Definition;
using Orchestra.Contracts.Config;

namespace Orchestra.Bundle.WebProfilerBundle.DependencyInjection;

public sealed class WebProfilerConfiguration : IConfiguration
{
    public ITreeBuilder GetConfigTreeBuilder()
    {
        var treeBuilder = new TreeBuilder(WebProfilerParameters.Alias);

        treeBuilder.RootNode
            .IgnoreExtraKeys(remove: false)
            .Children()
            .BooleanNode(WebProfilerParameters.ToolbarConfigKey).DefaultValue(WebProfilerParameters.DefaultToolbarEnabled).End()
            .IntegerNode(WebProfilerParameters.MaxProfilesConfigKey).Min(1).DefaultValue(WebProfilerParameters.DefaultMaxProfiles).End()
            .End();

        return treeBuilder;
    }
}