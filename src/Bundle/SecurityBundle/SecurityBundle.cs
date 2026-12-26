using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Bundle.SecurityBundle.DependencyInjection;
using Orchestra.Bundle.SecurityBundle.DependencyInjection.Compiler;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.ExpressionLanguage;
using Orchestra.Component.Security.Core;
using Orchestra.Contracts.ExpressionLanguage;

namespace Orchestra.Bundle.SecurityBundle;

public sealed class SecurityBundle : IOrchestraBundle
{
    public string Alias => SecurityParameters.Alias;

    public void Build(ContainerBuilder container, ConfigurationTree config)
    {
        new SecurityExtension().Load(config, container);
        container.AddCompilerPass(new RegisterAuthenticatorsPass());
    }

    public void Boot(IOrchestraContainer container)
    {
        var securityContext = container.Get<SecurityContext>();

        if (container.Has(typeof(IExpressionLanguage)) &&
            container.Get<IExpressionLanguage>() is ExpressionEvaluator eval)
        {
            eval.RegisterFunction(SecurityParameters.IsGrantedFunction, args =>
                args.Length > 0 && args[0] is string role && securityContext.IsGranted(role));
        }
    }
}