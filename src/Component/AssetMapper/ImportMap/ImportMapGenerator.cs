using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Orchestra.Component.AssetMapper.Exception;
using Orchestra.Contracts.AssetMapper;

namespace Orchestra.Component.AssetMapper.ImportMap;

public sealed class ImportMapGenerator : IImportMapGenerator
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly IAssetMapper _assetMapper;
    private readonly List<ImportMapEntry> _entries = [];

    public ImportMapGenerator(IAssetMapper assetMapper, IEnumerable<ImportMapEntry>? entries = null)
    {
        ArgumentNullException.ThrowIfNull(assetMapper);
        _assetMapper = assetMapper;
        if (entries is not null)
            _entries.AddRange(entries);
    }

    public ImportMapGenerator AddEntry(ImportMapEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (string.IsNullOrWhiteSpace(entry.ImportName))
            throw new InvalidImportMapException("ImportMap entry importName must not be empty.");
        if (string.IsNullOrWhiteSpace(entry.Path))
            throw new InvalidImportMapException($"ImportMap entry \"{entry.ImportName}\" path must not be empty.");

        _entries.RemoveAll(e => string.Equals(e.ImportName, entry.ImportName, StringComparison.Ordinal));
        _entries.Add(entry);
        return this;
    }

    public static ImportMapGenerator FromJson(string json, IAssetMapper assetMapper)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        ArgumentNullException.ThrowIfNull(assetMapper);

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                throw new InvalidImportMapException("ImportMap JSON root must be an object.");

            var generator = new ImportMapGenerator(assetMapper);
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (prop.Value.ValueKind == JsonValueKind.String)
                {
                    var path = prop.Value.GetString()!;
                    var type = path.EndsWith(".css", StringComparison.OrdinalIgnoreCase)
                        ? ImportMapType.Css
                        : ImportMapType.Import;
                    generator.AddEntry(new ImportMapEntry(prop.Name, path, type));
                    continue;
                }

                if (prop.Value.ValueKind != JsonValueKind.Object)
                    throw new InvalidImportMapException($"Invalid ImportMap entry for \"{prop.Name}\".");

                var entryPath = prop.Value.TryGetProperty("path", out var pathProp) && pathProp.ValueKind == JsonValueKind.String
                    ? pathProp.GetString()!
                    : prop.Value.TryGetProperty("url", out var urlProp) && urlProp.ValueKind == JsonValueKind.String
                        ? urlProp.GetString()!
                        : throw new InvalidImportMapException($"ImportMap entry \"{prop.Name}\" must define \"path\" or \"url\".");

                var typeStr = prop.Value.TryGetProperty("type", out var typeProp) && typeProp.ValueKind == JsonValueKind.String
                    ? typeProp.GetString()
                    : null;

                var entryType = typeStr?.ToLowerInvariant() switch
                {
                    "css" => ImportMapType.Css,
                    "js" => ImportMapType.Js,
                    _ => entryPath.EndsWith(".css", StringComparison.OrdinalIgnoreCase) ? ImportMapType.Css : ImportMapType.Import
                };

                var isEntrypoint = prop.Value.TryGetProperty("entrypoint", out var epProp) && epProp.ValueKind == JsonValueKind.True;
                var preload = prop.Value.TryGetProperty("preload", out var plProp) && plProp.ValueKind == JsonValueKind.True;
                var integrity = prop.Value.TryGetProperty("integrity", out var intProp) && intProp.ValueKind == JsonValueKind.String
                    ? intProp.GetString()
                    : null;

                generator.AddEntry(new ImportMapEntry(prop.Name, entryPath, entryType, isEntrypoint, preload, integrity));
            }

            return generator;
        }
        catch (JsonException ex)
        {
            throw new InvalidImportMapException("Failed to parse ImportMap JSON configuration.", ex);
        }
    }

    public IReadOnlyList<ImportMapEntry> GetEntries() => [.. _entries];

    public string GenerateJson(IEnumerable<string>? entrypoints = null)
    {
        var imports = new Dictionary<string, string>(StringComparer.Ordinal);
        var integrity = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var entry in _entries)
        {
            if (entry.Type == ImportMapType.Css)
                continue;

            var resolvedUrl = ResolveEntryUrl(entry.Path);
            imports[entry.ImportName] = resolvedUrl;

            if (!string.IsNullOrWhiteSpace(entry.Integrity))
                integrity[resolvedUrl] = entry.Integrity;
        }

        var payload = new ImportMapPayload(
            imports,
            integrity.Count > 0 ? integrity : null);

        return JsonSerializer.Serialize(payload, SerializerOptions);
    }

    public string RenderHtml(IEnumerable<string>? entrypoints = null)
    {
        var requestedEntrypoints = entrypoints is null
            ? _entries.Where(e => e.IsEntrypoint).Select(e => e.ImportName).ToHashSet(StringComparer.Ordinal)
            : entrypoints.ToHashSet(StringComparer.Ordinal);

        var sb = new StringBuilder();

        foreach (var entry in _entries)
        {
            if (entry.Type != ImportMapType.Css)
                continue;

            if (!entry.IsEntrypoint && !requestedEntrypoints.Contains(entry.ImportName))
                continue;

            var href = WebUtility.HtmlEncode(ResolveEntryUrl(entry.Path));
            var integrityAttr = string.IsNullOrWhiteSpace(entry.Integrity)
                ? string.Empty
                : $" integrity=\"{WebUtility.HtmlEncode(entry.Integrity)}\" crossorigin=\"anonymous\"";
            sb.AppendLine($"<link rel=\"stylesheet\" href=\"{href}\"{integrityAttr}>");
        }

        var json = GenerateJson(requestedEntrypoints);
        sb.AppendLine("<script type=\"importmap\">");
        sb.AppendLine(json);
        sb.AppendLine("</script>");

        var preloadedUrls = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in _entries)
        {
            if (entry.Type == ImportMapType.Css)
                continue;

            var isActiveEntrypoint = requestedEntrypoints.Contains(entry.ImportName);
            if (!entry.Preload && !isActiveEntrypoint)
                continue;

            var url = ResolveEntryUrl(entry.Path);
            if (!preloadedUrls.Add(url))
                continue;

            var encodedUrl = WebUtility.HtmlEncode(url);
            var integrityAttr = string.IsNullOrWhiteSpace(entry.Integrity)
                ? string.Empty
                : $" integrity=\"{WebUtility.HtmlEncode(entry.Integrity)}\" crossorigin=\"anonymous\"";
            sb.AppendLine($"<link rel=\"modulepreload\" href=\"{encodedUrl}\"{integrityAttr}>");
        }

        foreach (var entrypointName in requestedEntrypoints)
        {
            var entry = _entries.FirstOrDefault(e => string.Equals(e.ImportName, entrypointName, StringComparison.Ordinal));
            if (entry is null || entry.Type == ImportMapType.Css)
                continue;

            var escapedSpecifier = entry.ImportName.Replace("\\", "\\\\").Replace("'", "\\'");
            sb.AppendLine($"<script type=\"module\">import '{escapedSpecifier}';</script>");
        }

        return sb.ToString().TrimEnd();
    }

    private string ResolveEntryUrl(string path)
    {
        if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("//", StringComparison.Ordinal))
        {
            return path;
        }

        return _assetMapper.GetPublicPath(path);
    }

    private sealed record ImportMapPayload(
        [property: JsonPropertyName("imports")] Dictionary<string, string> Imports,
        [property: JsonPropertyName("integrity")] Dictionary<string, string>? Integrity);
}
