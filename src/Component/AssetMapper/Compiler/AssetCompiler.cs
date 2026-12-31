using Orchestra.Contracts.AssetMapper;

namespace Orchestra.Component.AssetMapper.Compiler;

public sealed class AssetCompiler : IAssetCompiler
{
    private readonly IReadOnlyList<IAssetCompiler> _compilers;

    public AssetCompiler()
        : this([new CssAssetUrlCompiler(), new JavaScriptImportCompiler(), new SourceMappingUrlCompiler()])
    {
    }

    public AssetCompiler(IEnumerable<IAssetCompiler> compilers)
    {
        ArgumentNullException.ThrowIfNull(compilers);
        _compilers = [.. compilers];
    }

    public bool Supports(MappedAsset asset) => _compilers.Any(c => c.Supports(asset));

    public string Compile(string content, MappedAsset asset, IAssetMapper assetMapper)
    {
        var current = content;
        foreach (var compiler in _compilers)
        {
            if (compiler.Supports(asset))
                current = compiler.Compile(current, asset, assetMapper);
        }

        return current;
    }
}