using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel;

public sealed class CorsOptions
{
    public IReadOnlyList<string> AllowedOrigins { get; init; } = ["*"];
    public IReadOnlyList<string> AllowedMethods { get; init; } =
    [
        HttpMethods.Get,
        HttpMethods.Post,
        HttpMethods.Put,
        HttpMethods.Patch,
        HttpMethods.Delete,
        HttpMethods.Options
    ];
    public IReadOnlyList<string> AllowedHeaders { get; init; } =
    [
        HttpHeaders.ContentType,
        HttpHeaders.Authorization,
        HttpHeaders.XRequestedWith,
        HttpKernelHeaders.ApiToken
    ];
    public IReadOnlyList<string> ExposedHeaders { get; init; } = [];
    public bool AllowCredentials { get; init; }
    public int MaxAge { get; init; } = 3600;
    public string? PathPrefix { get; init; }
}