using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Bundle.SecurityBundle.DependencyInjection;
using Orchestra.Bundle.SecurityBundle.DependencyInjection.Compiler;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.ExpressionLanguage;
using Orchestra.Component.Security.Core;
using Orchestra.Contracts.Config;
using Orchestra.Contracts.ExpressionLanguage;

namespace Orchestra.Bundle.SecurityBundle;

public sealed class SecurityBundle : IOrchestraBundle, IConfiguration
{
    public string Alias => SecurityParameters.Alias;

    public ITreeBuilder GetConfigTreeBuilder()
        => new SecurityConfiguration().GetConfigTreeBuilder();

    public void Build(ContainerBuilder container, ConfigurationTree config)
    {
        new SecurityExtension().Load(config, container);
        container.AddCompilerPass(new RegisterVotersPass());
        container.AddCompilerPass(new RegisterAuthenticatorsPass());
    }

    public void Boot(IOrchestraContainer container)
    {
        var securityContext = container.Get<SecurityContext>();

        if (container.Has(typeof(IExpressionLanguage)) &&
            container.Get<IExpressionLanguage>() is ExpressionEvaluator eval)
        {
            eval.RegisterFunction(SecurityParameters.IsGrantedFunction, args =>
                args.Length switch
                {
                    1 when args[0] is string attr => securityContext.IsGranted(attr),
                    2 when args[0] is string attr => securityContext.IsGranted(attr, args[1]),
                    _ => false
                });
        }
    }
}