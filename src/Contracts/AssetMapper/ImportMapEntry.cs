namespace Orchestra.Contracts.AssetMapper;

public sealed record ImportMapEntry(
    string ImportName,
    string Path,
    ImportMapType Type = ImportMapType.Import,
    bool IsEntrypoint = false,
    bool Preload = false,
    string? Integrity = null);