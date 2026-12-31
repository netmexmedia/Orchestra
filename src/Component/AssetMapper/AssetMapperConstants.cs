namespace Orchestra.Component.AssetMapper;

public static class AssetMapperConstants
{
    public const string PublicPrefix = "/assets/";
    public const int DigestLength = 8;
    public const string ImmutableCacheControl = "public, max-age=31536000, immutable";
    public const string DefaultManifestFileName = "manifest.json";

    public const string CssMimeType = "text/css; charset=utf-8";
    public const string JavaScriptMimeType = "application/javascript; charset=utf-8";
    public const string JsonMimeType = "application/json; charset=utf-8";
    public const string SvgMimeType = "image/svg+xml";
    public const string OctetStreamMimeType = "application/octet-stream";
}