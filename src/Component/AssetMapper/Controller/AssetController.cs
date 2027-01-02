using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Routing.Attribute;
using Orchestra.Contracts.AssetMapper;
using Orchestra.Contracts.Routing.Exception;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.AssetMapper.Controller;

[AsController]
public class AssetController(IAssetMapper mapper)
{
    [Route("/assets/{*path}", methods: ["GET", "HEAD"])]
    public async Task<Response> Serve(string path, Request? request = null, CancellationToken cancellationToken = default)
    {
        var asset = mapper.GetAssetFromPublicPath(path);
        var file = asset?.SourcePath ?? mapper.ResolvePhysicalFile(path)
                   ?? throw new ResourceNotFoundException($"Asset \"{path}\" not found.");

        var etag = asset is not null ? $"\"{asset.Digest}\"" : null;
        if (etag is not null && request is not null)
        {
            var ifNoneMatch = request.Headers.Get<string>("If-None-Match");
            if (!string.IsNullOrEmpty(ifNoneMatch) && string.Equals(ifNoneMatch.Trim(), etag, StringComparison.Ordinal))
            {
                return new Response(string.Empty, HttpStatusCodes.NotModified, new Dictionary<string, object?>
                {
                    ["ETag"] = etag,
                    ["Cache-Control"] = AssetMapperConstants.ImmutableCacheControl
                });
            }
        }

        var contentType = MimeTypeResolver.GetMimeType(file);
        var headers = new Dictionary<string, object?>
        {
            ["Content-Type"] = contentType,
            ["Cache-Control"] = AssetMapperConstants.ImmutableCacheControl,
            ["X-Content-Type-Options"] = "nosniff"
        };

        if (etag is not null)
            headers["ETag"] = etag;

        if (MimeTypeResolver.IsTextAsset(file))
        {
            var content = asset?.Content ?? await File.ReadAllTextAsync(file, cancellationToken);
            return new Response(content, HttpStatusCodes.Ok, headers);
        }

        var bytes = await File.ReadAllBytesAsync(file, cancellationToken);
        return new StreamedResponse(
            async (stream, ct) => await stream.WriteAsync(bytes, ct),
            HttpStatusCodes.Ok,
            headers);
    }
}
