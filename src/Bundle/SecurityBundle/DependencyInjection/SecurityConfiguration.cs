using Orchestra.Component.Config.Definition;
using Orchestra.Contracts.Config;

namespace Orchestra.Bundle.SecurityBundle.DependencyInjection;

public sealed class SecurityConfiguration : IConfiguration
{
    public ITreeBuilder GetConfigTreeBuilder()
    {
        var treeBuilder = new TreeBuilder(SecurityParameters.Alias);

        treeBuilder.RootNode
            .IgnoreExtraKeys(remove: false)
            .Children()
                .VariableNode(SecurityParameters.RoleHierarchyKey).End()
                .VariableNode(SecurityParameters.FirewallsKey).End()
                .VariableNode(SecurityParameters.AccessControlKey).End()
                .ArrayNode(SecurityParameters.AccessDecisionManagerKey)
                    .Children()
                        .EnumNode(SecurityParameters.StrategyKey)
                            .Values("affirmative", "consensus", "unanimous")
                            .DefaultValue("affirmative")
                        .End()
                        .BooleanNode(SecurityParameters.AllowIfAllAbstainKey).DefaultValue(false).End()
                    .End()
                .End()
            .End();

        return treeBuilder;
    }
}