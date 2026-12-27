using System.Reflection;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.Config.Loader;
using Orchestra.Component.Console;
using Orchestra.Component.DependencyInjection;
using Orchestra.Contracts.Config;
using Orchestra.Contracts.HttpKernel;

namespace Orchestra.Bundle.FrameworkBundle;

public class OrchestraKernel
{
    private readonly List<IOrchestraBundle> _bundles = [];
    private readonly List<Action<ContainerBuilder>> _serviceConfigurators = [];
    private string _projectDir = Directory.GetCurrentDirectory();
    private string _configPath = Path.Combine(Directory.GetCurrentDirectory(), "config");
    private string _environment = NormalizeEnvironment(Environment.GetEnvironmentVariable("APP_ENV") ?? "dev");

    public ContainerBuilder Container { get; } = new();

    public OrchestraKernel SetProjectDirectory(string path) { _projectDir = path; _configPath = Path.Combine(path, "config"); return this; }
    public OrchestraKernel SetConfigDirectory(string path) { _configPath = path; return this; }
    public OrchestraKernel SetEnvironment(string env) { _environment = NormalizeEnvironment(env); return this; }
    public OrchestraKernel SetTranslationsDirectory(string path) { Container.SetParameter("framework.translations_path", path); return this; }
    public OrchestraKernel SetAssetsDirectory(string path) { Container.SetParameter("framework.assets_path", path); return this; }
    public OrchestraKernel SetDefaultLocale(string locale) { Container.SetParameter("framework.default_locale", locale); return this; }
    public OrchestraKernel RegisterApplicationAssembly(Assembly assembly) { Container.ScanAssembly(assembly); return this; }
    public OrchestraKernel ConfigureServices(Action<ContainerBuilder> configure) { _serviceConfigurators.Add(configure); return this; }
    public OrchestraKernel AddBundle<TBundle>() where TBundle : IOrchestraBundle, new() { _bundles.Add(new TBundle()); return this; }
    public OrchestraKernel AddBundle(IOrchestraBundle bundle) { _bundles.Add(bundle); return this; }

    public IHttpKernel Boot(bool debug = true)
    {
        Container.SetParameter("kernel.project_dir", _projectDir);
        Container.SetParameter("kernel.config_dir", _configPath);
        Container.SetParameter("kernel.environment", _environment);
        Container.SetParameter("kernel.debug", debug);

        var parser = new YamlDotNetFileParser();
        var typeResolver = new AppDomainTypeResolver();

        var yamlBundles = new BundlesYamlLoader(parser, typeResolver).Load<IOrchestraBundle>(_configPath, _environment);
        var activeBundles = yamlBundles.Count > 0
            ? yamlBundles.Concat(_bundles).DistinctBy(b => b.GetType()).ToList()
            : [new FrameworkBundle(), .. _bundles];

        var packageConfig = new PackageConfigLoader(parser).Load(_configPath, _environment);
        var processor = new ConfigurationProcessor();

        foreach (var bundle in activeBundles)
        {
            var assembly = bundle.GetBundleAssembly();
            if (assembly is not null)
                Container.ScanAssembly(assembly, t => !typeof(IOrchestraBundle).IsAssignableFrom(t));

            var rawSection = packageConfig.GetSection(bundle.Alias);
            var bundleConfig = bundle is IConfiguration configurable
                ? processor.ProcessConfiguration(configurable, [new Dictionary<string, object?>(rawSection.Root, StringComparer.OrdinalIgnoreCase)])
                : rawSection;

            bundle.Build(Container, bundleConfig);
        }

        new YamlServiceLoader(parser, typeResolver).Load(_configPath, Container, _environment);
        foreach (var configure in _serviceConfigurators)
            configure(Container);

        Container.Compile();

        foreach (var bundle in activeBundles)
            bundle.Boot(Container);

        return Container.Get<IHttpKernel>();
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

    private static string NormalizeEnvironment(string env) => env.Trim().ToLowerInvariant() switch
    {
        "development" => "dev",
        "production" => "prod",
        "staging" => "stage",
        var other => other
    };
}
