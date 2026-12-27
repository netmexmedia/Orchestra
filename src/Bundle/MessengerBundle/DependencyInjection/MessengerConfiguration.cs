using Orchestra.Component.Config.Definition;
using Orchestra.Contracts.Config;

namespace Orchestra.Bundle.MessengerBundle.DependencyInjection;

public sealed class MessengerConfiguration : IConfiguration
{
    public ITreeBuilder GetConfigTreeBuilder()
    {
        var treeBuilder = new TreeBuilder(MessengerParameters.Alias);

        treeBuilder.RootNode
            .IgnoreExtraKeys(remove: false)
            .Children()
                .ScalarNode(MessengerParameters.MailerDsnConfigKey).DefaultValue(null).End()
                .ScalarNode(MessengerParameters.ChatWebhookDsnConfigKey).DefaultValue(null).End()
                .ArrayNode("retry")
                    .Children()
                        .IntegerNode("max_retries").Min(0).DefaultValue(3).End()
                        .IntegerNode("delay_ms").Min(0).DefaultValue(1000).End()
                        .FloatNode("multiplier").Min(1.0).DefaultValue(2.0).End()
                        .IntegerNode("max_delay_ms").Min(0).DefaultValue(60000).End()
                    .End()
                .End()
            .End();

        return treeBuilder;
    }
}