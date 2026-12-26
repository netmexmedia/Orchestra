using System.Text.RegularExpressions;
using Orchestra.Bundle.FrameworkBundle.DependencyInjection;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Component.Security.Authentication;
using Orchestra.Component.Security.Authorization;
using Orchestra.Component.Security.Core;

namespace Orchestra.Bundle.SecurityBundle.DependencyInjection;

public sealed class SecurityExtension : BundleExtension
{
    public override string Alias => SecurityParameters.Alias;

    public override void Load(ConfigurationTree config, ContainerBuilder container)
    {
        LoadEmbeddedServices(typeof(SecurityBundle).Assembly, container);
        RegisterBundleCommands(typeof(SecurityBundle).Assembly, container);

        container.TryRegisterInstance(ParseRoleHierarchy(config.GetSection(SecurityParameters.RoleHierarchyKey)));
        container.TryRegisterInstance<IReadOnlyList<FirewallConfig>>(ParseFirewalls(config.GetSection(SecurityParameters.FirewallsKey)));
        container.TryRegisterInstance<IReadOnlyList<AccessControlRule>>(ParseAccessControl(config));
        container.TryRegisterInstance(new List<IAuthenticator>());

        RegisterFirewallListener(container);
    }

    private static void RegisterFirewallListener(ContainerBuilder container)
    {
        if (container.Has(typeof(FirewallListener)))
            return;

        var def = container.Register<FirewallListener>();
        def.Factory = c => new FirewallListener(
            c.Get<List<IAuthenticator>>(),
            c.Get<SecurityContext>(),
            c.Get<IReadOnlyList<FirewallConfig>>(),
            c.Get<IReadOnlyList<AccessControlRule>>());
        def.AddTag(ServiceTagNames.EventSubscriber);
    }

    private static RoleHierarchy ParseRoleHierarchy(ConfigurationTree section)
    {
        var map = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (role, targets) in section.Root)
        {
            if (targets is IEnumerable<object?> list)
                map[role] = list.Where(x => x is not null).Select(x => x!.ToString()!).ToList();
        }

        return new RoleHierarchy(map);
    }

    private static List<FirewallConfig> ParseFirewalls(ConfigurationTree section)
    {
        var list = new List<FirewallConfig>();
        foreach (var (name, raw) in section.Root)
        {
            if (raw is not Dictionary<string, object?> dict)
                continue;

            var tree = new ConfigurationTree(dict);
            var pattern = tree.GetString(SecurityParameters.PatternKey) ?? SecurityParameters.DefaultPattern;
            var securityEnabled = tree.GetBool(SecurityParameters.SecurityKey, defaultValue: true);
            var stateless = tree.GetBool(SecurityParameters.StatelessKey, defaultValue: false);

            list.Add(new FirewallConfig(name, new Regex(pattern, RegexOptions.Compiled), securityEnabled, stateless));
        }

        return list;
    }

    private static List<AccessControlRule> ParseAccessControl(ConfigurationTree section)
    {
        var rules = new List<AccessControlRule>();
        if (!section.Root.TryGetValue(SecurityParameters.AccessControlKey, out var raw) || raw is not IEnumerable<object?> items)
            return rules;

        foreach (var item in items.OfType<Dictionary<string, object?>>())
        {
            var tree = new ConfigurationTree(item);
            var path = tree.GetString(SecurityParameters.PathKey);
            if (string.IsNullOrWhiteSpace(path))
                continue;

            var roles = tree.GetStringList(SecurityParameters.RolesKey).ToList();
            if (roles.Count == 0 && tree.GetString(SecurityParameters.RolesKey) is { Length: > 0 } singleRole)
                roles.Add(singleRole);

            rules.Add(new AccessControlRule(new Regex(path, RegexOptions.Compiled), roles));
        }

        return rules;
    }
}
