namespace Orchestra.Contracts.AssetMapper;

public sealed record MappedAsset(
    string LogicalPath,
    string SourcePath,
    string PublicPath,
    string Digest,
    string? Content = null,
    bool IsVendor = false,
    IReadOnlyList<string>? JavaScriptImports = null,
    IReadOnlyList<string>? Dependencies = null);