using Orchestra.Bridge.Fluid;
using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpKernel.EventListener;
using Orchestra.Contracts.AssetMapper;
using Orchestra.Contracts.EventDispatcher;
using Orchestra.Contracts.Translation;

namespace Orchestra.Bundle.FluidBundle;

public sealed class FluidBundle : IOrchestraBundle
{
    public string Alias => "fluid";

    public void Build(ContainerBuilder container, ConfigurationTree config)
    {
        var defaultPath = Path.Combine(Directory.GetCurrentDirectory(), "templates");
        var templatesPath = config.GetString("templates_path")
                            ?? (container.Has(typeof(FluidOptions)) ? container.Get<FluidOptions>().TemplatesPath : defaultPath);

        var translator = container.Has(typeof(ITranslator)) ? container.Get<ITranslator>() : null;
        var assetMapper = container.Has(typeof(IAssetMapper)) ? container.Get<IAssetMapper>() : null;

        container.TryRegisterInstance(new FluidRenderer(templatesPath, translator, assetMapper));
    }

    public void Boot(IOrchestraContainer container)
    {
        var dispatcher = (EventDispatcher)container.Get<IEventDispatcher>();
        var renderer = container.Get<FluidRenderer>();
        var debug = container.Has(typeof(FluidOptions)) && container.Get<FluidOptions>().Debug;

        dispatcher.AddSubscriber(new FluidTemplateListener(renderer, debug));
    }
}