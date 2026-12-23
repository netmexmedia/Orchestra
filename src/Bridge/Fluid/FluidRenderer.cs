using System.Collections.Concurrent;
using System.Reflection;
using Fluid;
using Fluid.Values;
using Orchestra.Contracts.AssetMapper;
using Orchestra.Contracts.Translation;

namespace Orchestra.Bridge.Fluid;

public class FluidRenderer(string templatesDirectory, ITranslator? translator = null, IAssetMapper? assetMapper = null)
{
    private readonly FluidParser _parser = new();
    private readonly ConcurrentDictionary<string, IFluidTemplate> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly TemplateOptions _options = CreateDefaultOptions(templatesDirectory, translator, assetMapper);

    private static TemplateOptions CreateDefaultOptions(string templatesDirectory, ITranslator? translator, IAssetMapper? assetMapper)
    {
        var strategy = new DefaultMemberAccessStrategy();
        strategy.Register<object, object?>((obj, name) =>
        {
            if (obj is null) return null;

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
                throw new InvalidOperationException($"Template syntax error in \"{templatePath}\": {error}");
            }
            return parsed;
        });

        var context = new TemplateContext(model ?? new { }, _options);
        return await template.RenderAsync(context);
    }

    public void ClearCache() => _cache.Clear();
}
