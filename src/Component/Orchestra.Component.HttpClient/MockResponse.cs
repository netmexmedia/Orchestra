using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Orchestra.Component.HttpClient.Exception;
using Orchestra.Contracts.HttpClient;

namespace Orchestra.Component.HttpClient;

public sealed class MockResponse : IStreamableResponse
{
    private readonly IReadOnlyList<byte[]> _chunks;
    private readonly int _statusCode;
    private readonly IReadOnlyDictionary<string, IReadOnlyList<string>> _headers;
    private readonly System.Exception? _transportException;
    private readonly TimeSpan _chunkDelay;
    private readonly DateTimeOffset _startTime = DateTimeOffset.UtcNow;

    private string _url;
    private string _method;
    private object? _userData;
    private bool _canceled;
    private string? _error;

    public MockResponse(
        string body = "",
        int statusCode = 200,
        IReadOnlyDictionary<string, IEnumerable<string>>? headers = null,
        TimeSpan? chunkDelay = null)
        : this(new[] { Encoding.UTF8.GetBytes(body) }, statusCode, headers, chunkDelay)
    {
    }

    public MockResponse(
        IEnumerable<string> chunks,
        int statusCode = 200,
        IReadOnlyDictionary<string, IEnumerable<string>>? headers = null,
        TimeSpan? chunkDelay = null)
        : this(chunks.Select(c => Encoding.UTF8.GetBytes(c)), statusCode, headers, chunkDelay)
    {
    }

    public MockResponse(
        IEnumerable<byte[]> chunks,
        int statusCode = 200,
        IReadOnlyDictionary<string, IEnumerable<string>>? headers = null,
        TimeSpan? chunkDelay = null)
    {
        ArgumentNullException.ThrowIfNull(chunks);
        _chunks = chunks.ToArray();
        _statusCode = statusCode;
        _headers = NormalizeHeaders(headers);
        _chunkDelay = chunkDelay ?? TimeSpan.Zero;
        _url = "http://localhost/";
        _method = "GET";
    }

    private MockResponse(System.Exception transportException)
    {
        _transportException = transportException;
        _chunks = Array.Empty<byte[]>();
        _statusCode = 0;
        _headers = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        _error = transportException.Message;
        _url = "http://localhost/";
        _method = "GET";
    }

    public static MockResponse FromJson(
        object payload,
        int statusCode = 200,
        IReadOnlyDictionary<string, IEnumerable<string>>? headers = null,
        JsonSerializerOptions? serializerOptions = null)
    {
        var merged = new Dictionary<string, IEnumerable<string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["content-type"] = new[] { "application/json; charset=utf-8" }
        };
        if (headers is not null)
        {
            foreach (var kv in headers)
            {
                merged[kv.Key] = kv.Value;
            }
        }

        var json = JsonSerializer.Serialize(payload, serializerOptions ?? JsonSerializerOptions.Web);
        return new MockResponse(json, statusCode, merged);
    }

    public static MockResponse FromException(System.Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return new MockResponse(exception);
    }

    internal static MockResponse FromBytes(
        byte[] bytes,
        int statusCode,
        IReadOnlyDictionary<string, IReadOnlyList<string>> normalizedHeaders,
        string url,
        string method,
        object? userData)
    {
        var converted = normalizedHeaders.ToDictionary(
            k => k.Key,
            v => (IEnumerable<string>)v.Value,
            StringComparer.OrdinalIgnoreCase);
        var resp = new MockResponse(new[] { bytes }, statusCode, converted);
        resp.BindRequestContext(method, url, userData);
        return resp;
    }

    internal void BindRequestContext(string method, string url, object? userData)
    {
        _method = method;
        _url = url;
        _userData = userData;
    }

    public ValueTask<int> GetStatusCodeAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfTransportFailed();
        return ValueTask.FromResult(_statusCode);
    }

    public ValueTask<IReadOnlyDictionary<string, IReadOnlyList<string>>> GetHeadersAsync(
        bool throwOnError = true,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfTransportFailed();
        if (throwOnError)
        {
            ThrowIfHttpError();
        }
        return ValueTask.FromResult(_headers);
    }

    public async ValueTask<string> GetContentAsync(
        bool throwOnError = true,
        CancellationToken cancellationToken = default)
    {
        var bytes = await GetContentBytesAsync(throwOnError, cancellationToken).ConfigureAwait(false);
        return Encoding.UTF8.GetString(bytes);
    }

    public async ValueTask<byte[]> GetContentBytesAsync(
        bool throwOnError = true,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfTransportFailed();

        using var ms = new MemoryStream();
        await foreach (var chunk in StreamChunksAsync(null, cancellationToken).ConfigureAwait(false))
        {
            if (!chunk.Content.IsEmpty)
            {
                ms.Write(chunk.Content.Span);
            }
        }

        if (throwOnError)
        {
            ThrowIfHttpError();
        }

        return ms.ToArray();
    }

    public async ValueTask<T> ToObjectAsync<T>(
        bool throwOnError = true,
        JsonSerializerOptions? serializerOptions = null,
        CancellationToken cancellationToken = default)
    {
        var json = await GetContentAsync(throwOnError, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new DecodingException("Mock response body is empty.");
        }

        try
        {
            var result = JsonSerializer.Deserialize<T>(json, serializerOptions ?? JsonSerializerOptions.Web);
            return result ?? throw new DecodingException($"JSON deserialized to null for '{typeof(T).Name}'.");
        }
        catch (JsonException jex)
        {
            throw new DecodingException($"Failed to decode JSON in MockResponse: {jex.Message}", jex);
        }
    }

    public async ValueTask<JsonDocument> ToJsonDocumentAsync(
        bool throwOnError = true,
        CancellationToken cancellationToken = default)
    {
        var bytes = await GetContentBytesAsync(throwOnError, cancellationToken).ConfigureAwait(false);
        if (bytes.Length == 0)
        {
            throw new DecodingException("Mock response body is empty.");
        }

        try
        {
            return JsonDocument.Parse(bytes);
        }
        catch (JsonException jex)
        {
            throw new DecodingException($"Failed to parse JsonDocument in MockResponse: {jex.Message}", jex);
        }
    }

    public async IAsyncEnumerable<IChunk> StreamChunksAsync(
        TimeSpan? timeout,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ThrowIfTransportFailed();
        yield return Chunk.First();

        long offset = 0;
        foreach (var piece in _chunks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_canceled)
            {
                throw new TransportException("Mock response was canceled.");
            }

            if (_chunkDelay > TimeSpan.Zero)
            {
                if (timeout is { } slice && slice > TimeSpan.Zero && _chunkDelay > slice)
                {
                    await Task.Delay(slice, cancellationToken).ConfigureAwait(false);
                    yield return Chunk.Timeout(offset, $"Mock chunk delayed beyond {slice.TotalMilliseconds:F0}ms.");
                    await Task.Delay(_chunkDelay - slice, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    await Task.Delay(_chunkDelay, cancellationToken).ConfigureAwait(false);
                }
            }

            offset += piece.Length;
            yield return Chunk.Data(piece, offset);
        }

        yield return Chunk.Last(offset);
    }

    public void Cancel()
    {
        _canceled = true;
    }

    public object? GetInfo(string? type = null)
    {
        if (type is not null)
        {
            return type switch
            {
                "http_code" => _statusCode,
                "response_headers" => _headers,
                "url" => _url,
                "original_url" => _url,
                "http_method" => _method,
                "start_time" => _startTime,
                "total_time" => 0.0,
                "redirect_count" => 0,
                "redirect_url" => null,
                "error" => _error,
                "canceled" => _canceled,
                "user_data" => _userData,
                _ => null
            };
        }

        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["http_code"] = _statusCode,
            ["response_headers"] = _headers,
            ["url"] = _url,
            ["original_url"] = _url,
            ["http_method"] = _method,
            ["start_time"] = _startTime,
            ["total_time"] = 0.0,
            ["redirect_count"] = 0,
            ["redirect_url"] = null,
            ["error"] = _error,
            ["canceled"] = _canceled,
            ["user_data"] = _userData,
        };
    }

    private void ThrowIfTransportFailed()
    {
        if (_transportException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(_transportException).Throw();
        }
    }

    private void ThrowIfHttpError()
    {
        if (_statusCode is >= 300 and < 400)
        {
            throw new RedirectionException(this, _statusCode);
        }
        if (_statusCode is >= 400 and < 500)
        {
            throw new ClientException(this, _statusCode);
        }
        if (_statusCode >= 500)
        {
            throw new ServerException(this, _statusCode);
        }
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> NormalizeHeaders(
        IReadOnlyDictionary<string, IEnumerable<string>>? headers)
    {
        if (headers is null || headers.Count == 0)
        {
            return new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        }

        var dict = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, values) in headers)
        {
            dict[key.ToLowerInvariant()] = values.ToArray().AsReadOnly();
        }
        return dict;
    }

    public void Dispose()
    {
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
