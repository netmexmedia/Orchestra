using System.Collections.Concurrent;
using System.Reflection;
using Fluid;
using Fluid.Values;
using Orchestra.Bridge.Fluid.Exception;
using Orchestra.Bridge.Fluid.FileProvider;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Routing.Generator;
using Orchestra.Component.Security.Core;
using Orchestra.Contracts.AssetMapper;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Translation;

namespace Orchestra.Bridge.Fluid;

public class FluidRenderer(
    string templatesDirectory,
    ITranslator? translator = null,
    IAssetMapper? assetMapper = null,
    UrlGenerator? urlGenerator = null,
    ICsrfTokenManager? csrfTokenManager = null,
    SecurityContext? securityContext = null,
    RequestStack? requestStack = null,
    string environment = "dev")
{
    private readonly FluidParser _parser = new();
    private readonly ConcurrentDictionary<string, IFluidTemplate> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly TemplateOptions _options = CreateDefaultOptions(
        templatesDirectory,
        translator,
        assetMapper,
        urlGenerator,
        csrfTokenManager,
        securityContext);

    private static TemplateOptions CreateDefaultOptions(
        string templatesDirectory,
        ITranslator? translator,
        IAssetMapper? assetMapper,
        UrlGenerator? urlGenerator,
        ICsrfTokenManager? csrfTokenManager,
        SecurityContext? securityContext)
    {
        var strategy = new DefaultMemberAccessStrategy();
        strategy.Register<object, object?>((obj, name) =>
        {
            if (obj is null) return null;

            if (obj is IDictionary<string, object?> dict && dict.TryGetValue(name, out var dictVal))
                return dictVal;

            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase;
            var type = obj.GetType();

            var prop = type.GetProperty(name, flags);
            if (prop is not null)
                return prop.GetValue(obj);

            var field = type.GetField(name, flags);
            return field?.GetValue(obj);
        });

        var builder = new TemplateOptionsBuilder()
            .WithMemberAccessStrategy(() => strategy);

        if (Directory.Exists(templatesDirectory))
        {
            builder.WithFileProvider(new LocalTemplateFileProvider(templatesDirectory));
        }

        if (translator is not null)
        {
            builder.AddFilter("trans", (input, arguments, context) =>
            {
                var key = input.ToStringValue(context);
                var domain = arguments.At(0).IsNil() ? null : arguments.At(0).ToStringValue(context);
                var locale = arguments.At(1).IsNil() ? null : arguments.At(1).ToStringValue(context);

                var translated = translator.Trans(key, domain: domain, locale: locale);
                return StringValue.Create(translated);
            });
        }

        if (assetMapper is not null)
        {
            builder.AddFilter("asset", (input, _, context) =>
            {
                var path = input.ToStringValue(context);
                return StringValue.Create(assetMapper.GetPublicPath(path));
            });
        }

        if (urlGenerator is not null)
        {
            builder.AddFilter("path", (input, arguments, context) =>
            {
                var routeName = input.ToStringValue(context);
                Dictionary<string, object?>? routeParams = null;

                if (arguments.Count > 0)
                {
                    routeParams = new Dictionary<string, object?>(StringComparer.Ordinal);
                    foreach (var name in arguments.Names)
                    {
                        var val = arguments[name];
                        routeParams[name] = val.ToObjectValue(context);
                    }
                }

                return StringValue.Create(urlGenerator.Generate(routeName, routeParams));
            });
        }

        if (csrfTokenManager is not null)
        {
            builder.AddFilter("csrf_token", (input, _, context) =>
            {
                var tokenId = input.ToStringValue(context);
                if (string.IsNullOrWhiteSpace(tokenId))
                    tokenId = "submit";

                return StringValue.Create(csrfTokenManager.GetToken(tokenId).Value);
            });
        }

        if (securityContext is not null)
        {
            builder.AddFilter("is_granted", (input, _, context) =>
            {
                var role = input.ToStringValue(context);
                return BooleanValue.Create(!string.IsNullOrWhiteSpace(role) && securityContext.IsGranted(role));
            });
        }

        return builder.Build();
    }

    public async Task<string> RenderAsync(string templatePath, object? model = null)
    {
        var fullPath = Path.Combine(templatesDirectory, templatePath);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"Template \"{templatePath}\" not found at \"{fullPath}\".");
        }

        var template = _cache.GetOrAdd(fullPath, path =>
        {
            var source = File.ReadAllText(path);
            if (!_parser.TryParse(source, out var parsed, out var error))
            {
                throw new FluidBridgeException($"Template syntax error in \"{templatePath}\": {error}");
            }
            return parsed;
        });
        
        var context = new TemplateContext(model ?? new { }, _options);
        context.SetValue("app", BuildAppContext());
        if (securityContext is not null)
        {
            context.SetValue("is_granted", FunctionValue.Create((args, ctx) =>
            {
                var role = args.At(0).ToStringValue(ctx);
                var subject = args.Count > 1 ? args.At(1).ToObjectValue(ctx) : null;
                return BooleanValue.Create(!string.IsNullOrWhiteSpace(role) && securityContext.IsGranted(role, subject));
            }));
        }

        return await template.RenderAsync(context);
    }

    public void ClearCache() => _cache.Clear();

    private Dictionary<string, object?> BuildAppContext()
    {
        var currentRequest = requestStack?.CurrentRequest;
        var flashes = currentRequest?.Session?.ConsumeFlashes()
                      ?? new Dictionary<string, List<string>>();

        return new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["user"] = securityContext?.User,
            ["request"] = currentRequest,
            ["flashes"] = flashes,
            ["environment"] = environment
        };
    }
}
