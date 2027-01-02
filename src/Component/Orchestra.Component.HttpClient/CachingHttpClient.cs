using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Orchestra.Contracts.Cache;
using Orchestra.Contracts.HttpClient;

namespace Orchestra.Component.HttpClient;

public sealed class CachingHttpClient : IHttpClient
{
    private readonly IHttpClient _inner;
    private readonly ICacheItemPool _cachePool;
    private readonly HttpClientOptions _defaultOptions;
    private readonly int _defaultTtlSeconds;

    public CachingHttpClient(
        IHttpClient inner,
        ICacheItemPool cachePool,
        HttpClientOptions? defaultOptions = null,
        int defaultTtlSeconds = 0)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _cachePool = cachePool ?? throw new ArgumentNullException(nameof(cachePool));
        _defaultOptions = defaultOptions ?? new HttpClientOptions();
        _defaultTtlSeconds = Math.Max(0, defaultTtlSeconds);
    }

    public async Task<IResponse> RequestAsync(
        string method,
        string url,
        HttpClientOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedMethod = HttpClientOptionsResolver.NormalizeMethod(method);
        var effective = _defaultOptions.MergeWith(options);
        var resolvedUri = HttpClientOptionsResolver.ResolveUri(url, effective);

        // Only GET and HEAD are cacheable
        if (normalizedMethod is not ("GET" or "HEAD"))
        {
            return await _inner.RequestAsync(normalizedMethod, resolvedUri.ToString(), effective, cancellationToken).ConfigureAwait(false);
        }

        if (HasRequestNoStore(effective))
        {
            return await _inner.RequestAsync(normalizedMethod, resolvedUri.ToString(), effective, cancellationToken).ConfigureAwait(false);
        }

        var cacheKey = ComputeCacheKey(normalizedMethod, resolvedUri);
        var cacheItem = await _cachePool.GetItemAsync(cacheKey, cancellationToken).ConfigureAwait(false);
        CachedHttpEntry? cachedEntry = null;

        if (cacheItem.IsHit && cacheItem.Get() is string serialized)
        {
            cachedEntry = JsonSerializer.Deserialize<CachedHttpEntry>(serialized);
        }

        var now = DateTimeOffset.UtcNow;
        if (cachedEntry is not null && !HasRequestNoCache(effective) && cachedEntry.ExpiresAt > now)
        {
            return MockResponse.FromBytes(
                cachedEntry.Body,
                cachedEntry.StatusCode,
                ToReadOnlyHeaders(cachedEntry.Headers),
                resolvedUri.ToString(),
                normalizedMethod,
                effective.UserData);
        }

        // Attempt conditional revalidation if validators exist
        var requestOptions = effective;
        if (cachedEntry is not null && (!string.IsNullOrEmpty(cachedEntry.ETag) || !string.IsNullOrEmpty(cachedEntry.LastModified)))
        {
            var condHeaders = new Dictionary<string, IEnumerable<string>>(StringComparer.OrdinalIgnoreCase);
            if (effective.Headers is not null)
            {
                foreach (var kv in effective.Headers)
                {
                    condHeaders[kv.Key] = kv.Value;
                }
            }
            if (!string.IsNullOrEmpty(cachedEntry.ETag))
            {
                condHeaders["If-None-Match"] = new[] { cachedEntry.ETag };
            }
            if (!string.IsNullOrEmpty(cachedEntry.LastModified))
            {
                condHeaders["If-Modified-Since"] = new[] { cachedEntry.LastModified };
            }
            requestOptions = effective with { Headers = condHeaders };
        }

        var response = await _inner.RequestAsync(normalizedMethod, resolvedUri.ToString(), requestOptions, cancellationToken).ConfigureAwait(false);
        var statusCode = await response.GetStatusCodeAsync(cancellationToken).ConfigureAwait(false);

        if (statusCode == 304 && cachedEntry is not null)
        {
            var freshHeaders = await response.GetHeadersAsync(throwOnError: false, cancellationToken).ConfigureAwait(false);
            var mergedHeaders = MergeHeaders(cachedEntry.Headers, freshHeaders);
            var readOnlyMerged = ToReadOnlyHeaders(mergedHeaders);
            var ttl = ResolveTtlSeconds(readOnlyMerged);
            var refreshed = cachedEntry with
            {
                Headers = mergedHeaders,
                ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(ttl)
            };

            if (ttl > 0)
            {
                cacheItem.Set(JsonSerializer.Serialize(refreshed));
                cacheItem.ExpiresAfter(TimeSpan.FromSeconds(ttl));
                await _cachePool.SaveAsync(cacheItem, cancellationToken).ConfigureAwait(false);
            }

            response.Dispose();
            return MockResponse.FromBytes(
                refreshed.Body,
                refreshed.StatusCode,
                readOnlyMerged,
                resolvedUri.ToString(),
                normalizedMethod,
                effective.UserData);
        }

        if (statusCode == 200)
        {
            var respHeaders = await response.GetHeadersAsync(throwOnError: false, cancellationToken).ConfigureAwait(false);
            var ttl = ResolveTtlSeconds(respHeaders);
            var etag = GetFirstHeader(respHeaders, "etag");
            var lastModified = GetFirstHeader(respHeaders, "last-modified");

            if (ttl > 0 || !string.IsNullOrEmpty(etag) || !string.IsNullOrEmpty(lastModified))
            {
                var body = await response.GetContentBytesAsync(throwOnError: false, cancellationToken).ConfigureAwait(false);
                var entry = new CachedHttpEntry(
                    StatusCode: statusCode,
                    Headers: respHeaders.ToDictionary(k => k.Key, v => v.Value.ToArray(), StringComparer.OrdinalIgnoreCase),
                    Body: body,
                    ETag: etag,
                    LastModified: lastModified,
                    ExpiresAt: DateTimeOffset.UtcNow.AddSeconds(ttl));

                cacheItem.Set(JsonSerializer.Serialize(entry));
                if (ttl > 0)
                {
                    cacheItem.ExpiresAfter(TimeSpan.FromSeconds(ttl));
                }
                await _cachePool.SaveAsync(cacheItem, cancellationToken).ConfigureAwait(false);

                response.Dispose();
                return MockResponse.FromBytes(
                    body,
                    statusCode,
                    respHeaders,
                    resolvedUri.ToString(),
                    normalizedMethod,
                    effective.UserData);
            }
        }

        return response;
    }

    public IResponseStream Stream(IEnumerable<IResponse> responses, TimeSpan? timeout = null)
        => _inner.Stream(responses, timeout);

    public IHttpClient WithOptions(HttpClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new CachingHttpClient(_inner, _cachePool, _defaultOptions.MergeWith(options), _defaultTtlSeconds);
    }

    private int ResolveTtlSeconds(IReadOnlyDictionary<string, IReadOnlyList<string>> headers)
    {
        var cc = GetFirstHeader(headers, "cache-control");
        if (!string.IsNullOrWhiteSpace(cc))
        {
            if (cc.Contains("no-store", StringComparison.OrdinalIgnoreCase) ||
                cc.Contains("private", StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            if (cc.Contains("no-cache", StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            if (TryExtractMaxAge(cc, "s-maxage=", out var sMaxAge))
            {
                return sMaxAge;
            }

            if (TryExtractMaxAge(cc, "max-age=", out var maxAge))
            {
                return maxAge;
            }
        }

        var expires = GetFirstHeader(headers, "expires");
        if (!string.IsNullOrWhiteSpace(expires) &&
            DateTimeOffset.TryParse(expires, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var expDate))
        {
            var diff = (int)Math.Floor((expDate - DateTimeOffset.UtcNow).TotalSeconds);
            return Math.Max(0, diff);
        }

        return _defaultTtlSeconds;
    }

    private static bool TryExtractMaxAge(string cacheControl, string directive, out int seconds)
    {
        var idx = cacheControl.IndexOf(directive, StringComparison.OrdinalIgnoreCase);
        if (idx >= 0)
        {
            var span = cacheControl.AsSpan(idx + directive.Length);
            var end = 0;
            while (end < span.Length && char.IsDigit(span[end]))
            {
                end++;
            }
            if (end > 0 && int.TryParse(span[..end], NumberStyles.Integer, CultureInfo.InvariantCulture, out seconds))
            {
                return true;
            }
        }
        seconds = 0;
        return false;
    }

    private static bool HasRequestNoStore(HttpClientOptions options)
    {
        var cc = GetRequestHeader(options, "cache-control");
        return cc is not null && cc.Contains("no-store", StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasRequestNoCache(HttpClientOptions options)
    {
        var cc = GetRequestHeader(options, "cache-control");
        return cc is not null && cc.Contains("no-cache", StringComparison.OrdinalIgnoreCase);
    }

    private static string? GetRequestHeader(HttpClientOptions options, string name)
    {
        if (options.Headers is null)
        {
            return null;
        }
        foreach (var (k, v) in options.Headers)
        {
            if (string.Equals(k, name, StringComparison.OrdinalIgnoreCase))
            {
                return string.Join(", ", v);
            }
        }
        return null;
    }

    private static string? GetFirstHeader(IReadOnlyDictionary<string, IReadOnlyList<string>> headers, string name)
    {
        return headers.TryGetValue(name, out var values) && values.Count > 0 ? values[0] : null;
    }

    private static Dictionary<string, string[]> MergeHeaders(
        Dictionary<string, string[]> original,
        IReadOnlyDictionary<string, IReadOnlyList<string>> updates)
    {
        var merged = new Dictionary<string, string[]>(original, StringComparer.OrdinalIgnoreCase);
        foreach (var (k, v) in updates)
        {
            merged[k] = v.ToArray();
        }
        return merged;
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> ToReadOnlyHeaders(
        Dictionary<string, string[]> headers)
    {
        var result = new Dictionary<string, IReadOnlyList<string>>(headers.Count, StringComparer.OrdinalIgnoreCase);
        foreach (var (k, v) in headers)
        {
            result[k] = v;
        }
        return result;
    }

    private static string ComputeCacheKey(string method, Uri uri)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{method}:{uri}"));
        return "http_cache_" + Convert.ToHexStringLower(hash);
    }

    private sealed record CachedHttpEntry(
        int StatusCode,
        Dictionary<string, string[]> Headers,
        byte[] Body,
        string? ETag,
        string? LastModified,
        DateTimeOffset ExpiresAt);
}
