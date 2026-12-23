using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Routing.Attribute;
using Orchestra.Component.Routing.Exception;
using Orchestra.Contracts.AssetMapper;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.AssetMapper.Controller;

[AsController]
public class AssetController(IAssetMapper mapper)
{
    [Route("/assets/{*path}", methods: ["GET"])]
    public async Task<Response> Serve(string path, CancellationToken cancellationToken)
    {
        var file = mapper.ResolvePhysicalFile(path)
                   ?? throw new ResourceNotFoundException($"Asset \"{path}\" not found.");

        var content = await File.ReadAllTextAsync(file, cancellationToken);
        var contentType = Path.GetExtension(file).ToLowerInvariant() switch
        {
            ".css" => "text/css; charset=utf-8",
            ".js" => "application/javascript; charset=utf-8",
            ".json" => "application/json; charset=utf-8",
            ".svg" => "image/svg+xml",
            _ => "text/plain; charset=utf-8"
        };

        return new Response(content, 200, new Dictionary<string, object?>
        {
            ["Content-Type"] = contentType,
            ["Cache-Control"] = "public, max-age=31536000, immutable"
        });
    }
}