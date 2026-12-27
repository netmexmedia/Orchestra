using Orchestra.Component.Config.Definition;
using Orchestra.Contracts.Config;

namespace Orchestra.Bundle.FrameworkBundle.DependencyInjection;

public sealed class FrameworkConfiguration : IConfiguration
{
    public ITreeBuilder GetConfigTreeBuilder()
    {
        var treeBuilder = new TreeBuilder(FrameworkParameters.Alias);

        treeBuilder.RootNode
            .IgnoreExtraKeys(remove: false)
                .Children()
                    .ScalarNode("secret").DefaultValue(string.Empty).End()
                    .ScalarNode(FrameworkParameters.DefaultLocaleConfigKey).DefaultValue(FrameworkParameters.FallbackLocale).End()
                    .ScalarNode(FrameworkParameters.TranslationsPathConfigKey).DefaultValue(FrameworkParameters.DefaultTranslationsDir).End()
                    .ScalarNode(FrameworkParameters.AssetsPathConfigKey).DefaultValue(FrameworkParameters.DefaultAssetsDir).End()
                    .ArrayNode("cors")
                        .Children()
                            .BooleanNode("enabled").DefaultValue(false).End()
                            .ArrayNode("allowed_origins")
                                .ScalarPrototype().EndPrototype()
                            .End()
                            .ArrayNode("allowed_methods")
                                .ScalarPrototype().EndPrototype()
                            .End()
                            .ArrayNode("allowed_headers")
                                .ScalarPrototype().EndPrototype()
                            .End()
                            .ArrayNode("exposed_headers")
                                .ScalarPrototype().EndPrototype()
                        .End()
                        .BooleanNode("allow_credentials").DefaultValue(false).End()
                        .IntegerNode("max_age").Min(0).DefaultValue(3600).End()
                        .ScalarNode("path_prefix").DefaultValue(null).End()
                    .End()
                .End()
            .End();

        return treeBuilder;
    }
}