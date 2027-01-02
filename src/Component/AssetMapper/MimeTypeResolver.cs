namespace Orchestra.Component.AssetMapper;

public static class MimeTypeResolver
{
    private static readonly Dictionary<string, string> MimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".css"] = AssetMapperConstants.CssMimeType,
        [".js"] = AssetMapperConstants.JavaScriptMimeType,
        [".mjs"] = AssetMapperConstants.JavaScriptMimeType,
        [".json"] = AssetMapperConstants.JsonMimeType,
        [".map"] = AssetMapperConstants.JsonMimeType,
        [".svg"] = AssetMapperConstants.SvgMimeType,
        [".html"] = "text/html; charset=utf-8",
        [".htm"] = "text/html; charset=utf-8",
        [".xml"] = "application/xml; charset=utf-8",
        [".txt"] = "text/plain; charset=utf-8",
        [".csv"] = "text/csv; charset=utf-8",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".webp"] = "image/webp",
        [".avif"] = "image/avif",
        [".ico"] = "image/x-icon",
        [".woff"] = "font/woff",
        [".woff2"] = "font/woff2",
        [".ttf"] = "font/ttf",
        [".otf"] = "font/otf",
        [".eot"] = "application/vnd.ms-fontobject",
        [".wasm"] = "application/wasm",
        [".webmanifest"] = "application/manifest+json; charset=utf-8"
    };

    private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".css", ".js", ".mjs", ".json", ".map", ".svg", ".html", ".htm", ".xml", ".txt", ".csv", ".webmanifest"
    };

    public static string GetMimeType(string path)
    {
        var ext = Path.GetExtension(path);
        return !string.IsNullOrEmpty(ext) && MimeTypes.TryGetValue(ext, out var mime)
            ? mime
            : AssetMapperConstants.OctetStreamMimeType;
    }

    public static bool IsTextAsset(string path)
    {
        var ext = Path.GetExtension(path);
        return !string.IsNullOrEmpty(ext) && TextExtensions.Contains(ext);
    }
}