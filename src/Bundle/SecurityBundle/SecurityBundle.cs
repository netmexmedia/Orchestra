using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.ExpressionLanguage;
using Orchestra.Component.Security.Authentication;
using Orchestra.Component.Security.Authorization;
using Orchestra.Component.Security.Core;
using Orchestra.Contracts.EventDispatcher;
using Orchestra.Contracts.ExpressionLanguage;
using IAuthenticator = Orchestra.Component.Security.IAuthenticator;

namespace Orchestra.Bundle.SecurityBundle;

public sealed class SecurityBundle : IOrchestraBundle
{
    public string Alias => "security";

    public void Build(ContainerBuilder container, ConfigurationTree config)
    {
        var securityContext = new SecurityContext();
        container.TryRegisterInstance(securityContext);
        container.TryRegister<SessionAuthenticator>();

        if (container.Has(typeof(IExpressionLanguage)) &&
            container.Get<IExpressionLanguage>() is ExpressionEvaluator eval)
        {
            eval.RegisterFunction("is_granted", args =>
                args.Length > 0 && args[0] is string role && securityContext.IsGranted(role));
        }
    }

    public void Boot(IOrchestraContainer container)
    {
        var dispatcher = (EventDispatcher)container.Get<IEventDispatcher>();
        var securityContext = container.Get<SecurityContext>();
        var builder = container.Get<ContainerBuilder>();

        var authenticators = builder.Definitions.Values
            .Where(d => typeof(IAuthenticator).IsAssignableFrom(d.ImplementationType))
            .Select(d => (IAuthenticator)container.Get(d.ServiceType))
            .ToList();

        dispatcher.AddSubscriber(new FirewallListener(authenticators, securityContext));
    }
}