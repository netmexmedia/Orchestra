# Orchestra.Component.AssetMapper

Provides content-hashed public asset paths, physical asset resolution with path-traversal protection, and an HTTP controller for serving immutable static assets.

## Dependencies
- `Orchestra.Contracts.AssetMapper`
- `Orchestra.Contracts.Service`
- `Orchestra.Component.HttpFoundation`
- `Orchestra.Component.Routing`

## Basic Usage

```csharp
var mapper = new LocalAssetMapper("assets");
var fingerprintedUrl = mapper.GetPublicPath("styles/app.css");
// e.g. "/assets/styles/app-9f86d081.css"
```

## Key Features & Extension Points
* `LocalAssetMapper`: Computes and caches 8-character SHA-256 content digests, resolves fingerprinted or un-fingerprinted asset paths safely within the root assets directory, and supports `ClearCache()`.
* `AssetController`: Serves `GET /assets/{*path}` responses with inferred MIME types and `public, max-age=31536000`, immutable cache headers.

## Exceptions (`IAssetMapperException`)

| Exception                | When Thrown                                                   |
|--------------------------|---------------------------------------------------------------|
| `AssetNotFoundException` | Raised when a requested logical asset path cannot be located. |
