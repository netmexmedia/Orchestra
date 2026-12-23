using System.Reflection;
using Orchestra.Bridge.EntityFrameworkCore;
using Orchestra.Bridge.Fluid;
using Orchestra.Bundle.FrameworkBundle.Controller;
using Orchestra.Bundle.FrameworkBundle.DependencyInjection;
using Orchestra.Component.AssetMapper;
using Orchestra.Component.AssetMapper.Controller;
using Orchestra.Component.Clock;
using Orchestra.Component.Config.Loader;
using Orchestra.Component.Console;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.ExpressionLanguage;
using Orchestra.Component.HttpFoundation.Session;
using Orchestra.Component.HttpKernel;
using Orchestra.Component.HttpKernel.Controller;
using Orchestra.Component.HttpKernel.Controller.ArgumentResolver;
using Orchestra.Component.HttpKernel.EventListener;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.Lock;
using Orchestra.Component.Mercure;
using Orchestra.Component.Routing.Attribute;
using Orchestra.Component.Routing.Loader;
using Orchestra.Component.Routing.Matcher;
using Orchestra.Component.Security;
using Orchestra.Component.Security.Core;
using Orchestra.Component.Serializer;
using Orchestra.Component.Translation;
using Orchestra.Component.Validator;
using Orchestra.Component.Webhook;
using Orchestra.Component.Webhook.Controller;
using Orchestra.Contracts.AssetMapper;
using Orchestra.Contracts.Clock;
using Orchestra.Contracts.EventDispatcher;
using Orchestra.Contracts.ExpressionLanguage;
using Orchestra.Contracts.Lock;
using Orchestra.Contracts.Mercure;
using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Translation;
using Orchestra.Contracts.Validator;

namespace Orchestra.Bundle.FrameworkBundle;

public class OrchestraKernel
{
    private readonly List<IOrchestraBundle> _bundles = [];
    private string _configPath = Path.Combine(Directory.GetCurrentDirectory(), "config");
    private string _translationsPath = Path.Combine(Directory.GetCurrentDirectory(), "translations");
    private string _assetsPath = Path.Combine(Directory.GetCurrentDirectory(), "assets");
    private string _defaultLocale = "en";
    private string _environment = Environment.GetEnvironmentVariable("APP_ENV") ?? "dev";

    public ContainerBuilder Container { get; } = new();

    public OrchestraKernel SetConfigDirectory(string path) { _configPath = path; return this; }
    public OrchestraKernel SetEnvironment(string env) { _environment = env; return this; }
    public OrchestraKernel SetTranslationsDirectory(string path) { _translationsPath = path; return this; }
    public OrchestraKernel SetAssetsDirectory(string path) { _assetsPath = path; return this; }
    public OrchestraKernel SetDefaultLocale(string locale) { _defaultLocale = locale; return this; }
    public OrchestraKernel RegisterApplicationAssembly(Assembly assembly) { Container.ScanAssembly(assembly); return this; }
    public OrchestraKernel ConfigureServices(Action<ContainerBuilder> configure) { configure(Container); return this; }
    public OrchestraKernel AddBundle<TBundle>() where TBundle : IOrchestraBundle, new() { _bundles.Add(new TBundle()); return this; }
    public OrchestraKernel AddBundle(IOrchestraBundle bundle) { _bundles.Add(bundle); return this; }

    public HttpKernel Boot(bool debug = true)
    {
        // 1. Load YAML package configs & user services.yaml overrides first
        var yamlParser = new YamlDotNetFileParser();
        var packageConfig = new PackageConfigLoader(yamlParser).Load(_configPath, _environment);
        new YamlServiceLoader(yamlParser, new AppDomainTypeResolver()).Load(_configPath, Container, _environment);

        // 2. Core Framework Services (all TryRegister so user services.yaml wins)
        var dispatcher = new EventDispatcher();
        var sessionStorage = new SessionStorage();
        var frameworkCfg = packageConfig.GetSection("framework");
        var translator = new JsonFileTranslator(
            frameworkCfg.GetString("translations_path") ?? _translationsPath,
            frameworkCfg.GetString("default_locale") ?? _defaultLocale);
        var assetMapper = new LocalAssetMapper(frameworkCfg.GetString("assets_path") ?? _assetsPath);
        var hub = new InMemoryHub();

        Container.TryRegisterInstance(dispatcher);
        Container.TryRegisterInstance<IEventDispatcher>(dispatcher);
        Container.TryRegisterInstance(sessionStorage);
        Container.TryRegisterInstance(translator);
        Container.TryRegisterInstance<ITranslator>(translator);
        Container.TryRegisterInstance(assetMapper);
        Container.TryRegisterInstance<IAssetMapper>(assetMapper);
        Container.TryRegisterInstance(hub);
        Container.TryRegisterInstance<IHub>(hub);
        Container.TryRegisterInstance<ILockFactory>(new InMemoryLockFactory());
        Container.TryRegisterInstance<IClock>(new SystemClock());
        Container.TryRegisterInstance<IExpressionLanguage>(new ExpressionEvaluator());
        Container.TryRegisterInstance(new ConsoleApplication());

        Container.ScanAssembly(typeof(OrchestraKernel).Assembly, t => t.GetCustomAttribute<AsCommandAttribute>() is not null);
        Container.ScanAssembly(typeof(InMemoryHub).Assembly);
        Container.ScanAssembly(typeof(WebhookController).Assembly);
        Container.ScanAssembly(typeof(AssetController).Assembly);

        // 3. Build Registered Bundles
        foreach (var bundle in _bundles)
        {
            var assembly = bundle.GetBundleAssembly();
            if (assembly is not null && assembly != typeof(OrchestraKernel).Assembly)
                Container.ScanAssembly(assembly);

            bundle.Build(Container, packageConfig.GetSection(bundle.Alias));
        }

        Container.AddCompilerPass(new RegisterListenersPass());
        Container.AddCompilerPass(new RegisterCommandsPass());

        // 4. Routing, ArgumentResolvers & HttpKernel
        var controllerTypes = Container.Definitions.Values
            .Where(d => d.HasTag(ServiceTagNames.Controller) || d.ImplementationType.GetCustomAttribute<RouteAttribute>() is not null)
            .Select(d => d.ImplementationType)
            .Distinct();

        Container.TryRegisterInstance(AttributeRouteLoader.LoadFromTypes(controllerTypes));
        Container.TryRegister<UrlMatcher>();
        Container.TryRegister<IValidator, DataAnnotationsValidator>();
        Container.TryRegister<ISerializer, GroupAwareJsonSerializer>();
        Container.TryRegisterInstance(new ArgumentResolver([
            new RequestValueResolver(),
            new RequestAttributeValueResolver(),
            new RequestPayloadValueResolver(Container.Get<IValidator>()),
            new UploadedFileValueResolver(),
            new CurrentUserValueResolver(),
            new EntityValueResolver(Container),
            new ServiceValueResolver(Container)
        ]));
        Container.TryRegister<HttpKernel>();

        // 5. Compile Container & Boot Bundles
        Container.Compile();

        foreach (var bundle in _bundles)
            bundle.Boot(Container);

        AttachCorePipelineListeners(dispatcher, sessionStorage, translator, debug);
        return Container.Get<HttpKernel>();
    }

    private void AttachCorePipelineListeners(EventDispatcher dispatcher, SessionStorage sessionStorage, ITranslator translator, bool debug)
    {
        dispatcher.AddListener<ControllerEvent>(@event =>
        {
            if (@event.ControllerInstance is AbstractController baseCtrl)
            {
                baseCtrl.CurrentRequest = @event.Request;
                baseCtrl.SecurityContext = Container.Has(typeof(SecurityContext)) ? Container.Get<SecurityContext>() : null;
                baseCtrl.FluidRenderer = Container.Has(typeof(FluidRenderer)) ? Container.Get<FluidRenderer>() : null;
            }
        }, priority: 100);

        dispatcher.AddSubscriber(new SessionListener(sessionStorage));
        dispatcher.AddListener<RequestEvent>(@event =>
        {
            var queryLocale = @event.Request.Query.Get<string>("locale");
            if (!string.IsNullOrWhiteSpace(queryLocale))
            {
                @event.Request.Session?.Set("_locale", queryLocale);
                translator.Locale = queryLocale;
                return;
            }

            var sessionLocale = @event.Request.Session?.Get<string>("_locale");
            if (!string.IsNullOrWhiteSpace(sessionLocale))
                translator.Locale = sessionLocale;
        }, priority: 64);

        dispatcher.AddSubscriber(new RouterListener(Container.Get<UrlMatcher>()));
        dispatcher.AddSubscriber(new RateLimitListener());
        dispatcher.AddSubscriber(new JsonViewListener(Container.Get<ISerializer>()));
        dispatcher.AddSubscriber(new CacheListener());
        dispatcher.AddSubscriber(new ExceptionListener(debug));
    }

    public ConsoleApplication BootConsole() { Boot(); return Container.Get<ConsoleApplication>(); }

    public OrchestraKernel LoadDotEnv(string directoryPath)
    {
        foreach (var fileName in new[] { ".env", ".env.local" })
        {
            var filePath = Path.Combine(directoryPath, fileName);
            if (!File.Exists(filePath)) continue;

            foreach (var line in File.ReadAllLines(filePath))
            {
                var trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith('#')) continue;

                var idx = trimmed.IndexOf('=');
                if (idx <= 0) continue;

                Environment.SetEnvironmentVariable(trimmed[..idx].Trim(), trimmed[(idx + 1)..].Trim().Trim('"', '\''));
            }
        }
        return this;
    }
}
