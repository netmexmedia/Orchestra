using System.Net;

namespace Orchestra.Contracts.HttpClient;

public sealed record HttpClientOptions
{
    public HttpClientOptions()
    {
    }

    public HttpClientOptions(string? authBearer, object? json)
    {
        AuthBearer = authBearer;
        Json = json;
    }

    public string? BaseUri { get; init; }

    public string? AuthBasic { get; init; }

    public string? AuthBearer { get; init; }

    public IReadOnlyDictionary<string, object?>? Query { get; init; }

    public IReadOnlyDictionary<string, IEnumerable<string>>? Headers { get; init; }

    public object? Body { get; init; }

    public object? Json { get; init; }

    public int? MaxRedirects { get; init; }

    public Version? HttpVersion { get; init; }

    public TimeSpan? Timeout { get; init; }

    public TimeSpan? MaxDuration { get; init; }

    public IWebProxy? Proxy { get; init; }

    public bool? VerifyPeer { get; init; }

    public bool? VerifyHost { get; init; }

    public bool? Buffer { get; init; }

    public object? UserData { get; init; }

    public Action<long, long, IReadOnlyDictionary<string, object?>>? OnProgress { get; init; }

    public IReadOnlyDictionary<string, object?>? Vars { get; init; }

    public HttpClientOptions MergeWith(HttpClientOptions? overrides)
    {
        if (overrides is null)
        {
            return this;
        }

        Dictionary<string, object?>? mergedQuery = null;
        if (Query is not null || overrides.Query is not null)
        {
            mergedQuery = new Dictionary<string, object?>(StringComparer.Ordinal);
            if (Query is not null)
            {
                foreach (var kv in Query)
                {
                    mergedQuery[kv.Key] = kv.Value;
                }
            }
            if (overrides.Query is not null)
            {
                foreach (var kv in overrides.Query)
                {
                    mergedQuery[kv.Key] = kv.Value;
                }
            }
        }

        Dictionary<string, IEnumerable<string>>? mergedHeaders = null;
        if (Headers is not null || overrides.Headers is not null)
        {
            mergedHeaders = new Dictionary<string, IEnumerable<string>>(StringComparer.OrdinalIgnoreCase);
            if (Headers is not null)
            {
                foreach (var kv in Headers)
                {
                    mergedHeaders[kv.Key] = kv.Value.ToArray();
                }
            }
            if (overrides.Headers is not null)
            {
                foreach (var kv in overrides.Headers)
                {
                    mergedHeaders[kv.Key] = kv.Value.ToArray();
                }
            }
        }

        Dictionary<string, object?>? mergedVars = null;
        if (Vars is not null || overrides.Vars is not null)
        {
            mergedVars = new Dictionary<string, object?>(StringComparer.Ordinal);
            if (Vars is not null)
            {
                foreach (var kv in Vars)
                {
                    mergedVars[kv.Key] = kv.Value;
                }
            }
            if (overrides.Vars is not null)
            {
                foreach (var kv in overrides.Vars)
                {
                    mergedVars[kv.Key] = kv.Value;
                }
            }
        }

        return new HttpClientOptions
        {
            BaseUri = overrides.BaseUri ?? BaseUri,
            AuthBasic = overrides.AuthBasic ?? AuthBasic,
            AuthBearer = overrides.AuthBearer ?? AuthBearer,
            Query = mergedQuery,
            Headers = mergedHeaders,
            Body = overrides.Json is not null ? null : (overrides.Body ?? (overrides.Json is null && overrides.Body is not null ? null : Body)),
            Json = overrides.Body is not null ? null : (overrides.Json ?? Json),
            MaxRedirects = overrides.MaxRedirects ?? MaxRedirects,
            HttpVersion = overrides.HttpVersion ?? HttpVersion,
            Timeout = overrides.Timeout ?? Timeout,
            MaxDuration = overrides.MaxDuration ?? MaxDuration,
            Proxy = overrides.Proxy ?? Proxy,
            VerifyPeer = overrides.VerifyPeer ?? VerifyPeer,
            VerifyHost = overrides.VerifyHost ?? VerifyHost,
            Buffer = overrides.Buffer ?? Buffer,
            UserData = overrides.UserData ?? UserData,
            OnProgress = overrides.OnProgress ?? OnProgress,
            Vars = mergedVars,
        };
    }
}
