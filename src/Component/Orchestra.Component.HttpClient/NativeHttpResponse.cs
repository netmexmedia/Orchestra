using System.Diagnostics;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Orchestra.Component.HttpClient.Exception;
using Orchestra.Contracts.HttpClient;
using TimeoutException = Orchestra.Component.HttpClient.Exception.TimeoutException;

namespace Orchestra.Component.HttpClient;

internal sealed class NativeHttpResponse : IStreamableResponse
{
    private readonly HttpMessageInvoker _invoker;
    private readonly string _method;
    private readonly Uri _initialUri;
    private readonly HttpClientOptions _options;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly CancellationTokenSource _responseCts;
    private readonly long _startTimestamp;
    private readonly DateTimeOffset _startTime;

    private readonly TaskCompletionSource<HttpResponseMessage> _headersTcs =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Lock _stateLock = new();

    private Channel<IChunk>? _chunkChannel;
    private MemoryStream? _bufferStream;
    private byte[]? _cachedBytes;
    private IReadOnlyDictionary<string, IReadOnlyList<string>>? _normalizedHeaders;
    private Uri _finalUri;
    private string _finalMethod;
    private int _redirectCount;
    private string? _error;
    private bool _canceled;
    private bool _pumpStarted;
    private bool _bodyConsumed;
    private bool _disposed;
    private double? _totalTimeSeconds;
    private HttpResponseMessage? _rawMessage;

    public NativeHttpResponse(
        HttpMessageInvoker invoker,
        string method,
        Uri initialUri,
        HttpClientOptions options,
        JsonSerializerOptions jsonOptions,
        CancellationToken externalToken)
    {
        _invoker = invoker;
        _method = method;
        _initialUri = initialUri;
        _finalUri = initialUri;
        _finalMethod = method;
        _options = options;
        _jsonOptions = jsonOptions;
        _responseCts = CancellationTokenSource.CreateLinkedTokenSource(externalToken);
        _startTimestamp = Stopwatch.GetTimestamp();
        _startTime = DateTimeOffset.UtcNow;

        if (_options.MaxDuration is { } maxDuration && maxDuration > TimeSpan.Zero)
        {
            _responseCts.CancelAfter(maxDuration);
        }

        _ = ExecuteRequestAsync();
    }

    private async Task ExecuteRequestAsync()
    {
        var maxRedirects = _options.MaxRedirects ?? HttpClientOptionsResolver.DefaultMaxRedirects;
        var inactivityTimeout = _options.Timeout ?? HttpClientOptionsResolver.DefaultTimeout;
        var currentUri = _initialUri;
        var currentMethod = _method;
        var currentOptions = _options;

        try
        {
            while (true)
            {
                using var request = HttpClientOptionsResolver.BuildRequestMessage(
                    currentMethod,
                    currentUri,
                    currentOptions,
                    _jsonOptions);

                using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(_responseCts.Token);
                if (inactivityTimeout > TimeSpan.Zero && inactivityTimeout != System.Threading.Timeout.InfiniteTimeSpan)
                {
                    attemptCts.CancelAfter(inactivityTimeout);
                }

                HttpResponseMessage response;
                try
                {
                    response = await _invoker.SendAsync(request, attemptCts.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException oce) when (!_responseCts.IsCancellationRequested && attemptCts.IsCancellationRequested)
                {
                    throw new TimeoutException($"Request to \"{currentUri}\" timed out after {inactivityTimeout.TotalSeconds:F2}s.", oce);
                }
                catch (OperationCanceledException oce) when (_options.MaxDuration.HasValue && !_canceled)
                {
                    throw new TimeoutException($"Request to \"{currentUri}\" exceeded max_duration of {_options.MaxDuration.Value.TotalSeconds:F2}s.", oce);
                }
                catch (HttpRequestException hre)
                {
                    throw new TransportException($"Transport failure for \"{currentUri}\": {hre.Message}", hre);
                }

                var status = (int)response.StatusCode;
                if (IsRedirectStatus(status) &&
                    response.Headers.Location is { } location &&
                    maxRedirects > 0 &&
                    _redirectCount < maxRedirects)
                {
                    var nextUri = location.IsAbsoluteUri ? location : new Uri(currentUri, location);
                    if (nextUri.Scheme is not ("http" or "https"))
                    {
                        response.Dispose();
                        throw new TransportException($"Refusing redirect to unsupported scheme \"{nextUri.Scheme}\".");
                    }

                    // Cross-origin redirect strips Authorization header
                    var stripAuth = !string.Equals(currentUri.Host, nextUri.Host, StringComparison.OrdinalIgnoreCase)
                                    || currentUri.Port != nextUri.Port
                                    || !string.Equals(currentUri.Scheme, nextUri.Scheme, StringComparison.OrdinalIgnoreCase);

                    var nextMethod = currentMethod;
                    var dropBody = false;
                    if (status is 301 or 302 && string.Equals(currentMethod, "POST", StringComparison.OrdinalIgnoreCase))
                    {
                        nextMethod = "GET";
                        dropBody = true;
                    }
                    else if (status == 303 && currentMethod is not ("GET" or "HEAD"))
                    {
                        nextMethod = "GET";
                        dropBody = true;
                    }

                    response.Dispose();
                    _redirectCount++;
                    currentUri = nextUri;
                    currentMethod = nextMethod;
                    _finalUri = nextUri;
                    _finalMethod = nextMethod;

                    if (stripAuth || dropBody)
                    {
                        currentOptions = currentOptions with
                        {
                            AuthBasic = stripAuth ? null : currentOptions.AuthBasic,
                            AuthBearer = stripAuth ? null : currentOptions.AuthBearer,
                            Body = dropBody ? null : currentOptions.Body,
                            Json = dropBody ? null : currentOptions.Json,
                        };
                    }

                    continue;
                }

                _rawMessage = response;
                _normalizedHeaders = ExtractNormalizedHeaders(response);
                _headersTcs.TrySetResult(response);
                EnsurePumpStarted(response);
                return;
            }
        }
        catch (System.Exception ex)
        {
            _error = ex.Message;
            _totalTimeSeconds ??= Stopwatch.GetElapsedTime(_startTimestamp).TotalSeconds;
            _headersTcs.TrySetException(ex);
        }
    }

    private void EnsurePumpStarted(HttpResponseMessage response)
    {
        lock (_stateLock)
        {
            if (_pumpStarted)
            {
                return;
            }
            _pumpStarted = true;
            _chunkChannel = Channel.CreateUnbounded<IChunk>(new UnboundedChannelOptions
            {
                SingleReader = false,
                SingleWriter = true
            });
            if (_options.Buffer ?? true)
            {
                _bufferStream = new MemoryStream();
            }
        }

        _ = PumpBodyAsync(response, _chunkChannel!.Writer);
    }

    private async Task PumpBodyAsync(HttpResponseMessage response, ChannelWriter<IChunk> writer)
    {
        var inactivityTimeout = _options.Timeout ?? HttpClientOptionsResolver.DefaultTimeout;
        var totalBytes = response.Content.Headers.ContentLength ?? -1L;
        long offset = 0;

        try
        {
            await writer.WriteAsync(Chunk.First(), CancellationToken.None).ConfigureAwait(false);
            NotifyProgress(0, totalBytes);

            await using var stream = await response.Content.ReadAsStreamAsync(_responseCts.Token).ConfigureAwait(false);
            var buffer = new byte[16384];

            while (true)
            {
                using var readCts = CancellationTokenSource.CreateLinkedTokenSource(_responseCts.Token);
                if (inactivityTimeout > TimeSpan.Zero && inactivityTimeout != System.Threading.Timeout.InfiniteTimeSpan)
                {
                    readCts.CancelAfter(inactivityTimeout);
                }

                int read;
                try
                {
                    read = await stream.ReadAsync(buffer.AsMemory(), readCts.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException oce) when (!_responseCts.IsCancellationRequested && readCts.IsCancellationRequested)
                {
                    var timeoutEx = new TimeoutException($"Response stream timed out after {inactivityTimeout.TotalSeconds:F2}s of inactivity.", oce);
                    _error = timeoutEx.Message;
                    await writer.WriteAsync(Chunk.Timeout(offset, timeoutEx.Message), CancellationToken.None).ConfigureAwait(false);
                    writer.TryComplete(timeoutEx);
                    return;
                }

                if (read == 0)
                {
                    break;
                }

                var copy = new byte[read];
                Buffer.BlockCopy(buffer, 0, copy, 0, read);

                lock (_stateLock)
                {
                    _bufferStream?.Write(copy, 0, read);
                }

                offset += read;
                NotifyProgress(offset, totalBytes);
                await writer.WriteAsync(Chunk.Data(copy, offset), CancellationToken.None).ConfigureAwait(false);
            }

            lock (_stateLock)
            {
                if (_bufferStream is not null)
                {
                    _cachedBytes = _bufferStream.ToArray();
                    _bufferStream.Dispose();
                    _bufferStream = null;
                }
                _bodyConsumed = true;
                _totalTimeSeconds = Stopwatch.GetElapsedTime(_startTimestamp).TotalSeconds;
            }

            await writer.WriteAsync(Chunk.Last(offset), CancellationToken.None).ConfigureAwait(false);
            writer.TryComplete();
        }
        catch (OperationCanceledException oce) when (_canceled)
        {
            _error = "Response was canceled.";
            _totalTimeSeconds ??= Stopwatch.GetElapsedTime(_startTimestamp).TotalSeconds;
            await writer.WriteAsync(Chunk.Failure(offset, _error), CancellationToken.None).ConfigureAwait(false);
            writer.TryComplete(new TransportException(_error, oce));
        }
        catch (OperationCanceledException oce) when (_options.MaxDuration.HasValue)
        {
            var timeoutEx = new TimeoutException($"Response exceeded max_duration of {_options.MaxDuration.Value.TotalSeconds:F2}s.", oce);
            _error = timeoutEx.Message;
            _totalTimeSeconds ??= Stopwatch.GetElapsedTime(_startTimestamp).TotalSeconds;
            await writer.WriteAsync(Chunk.Timeout(offset, timeoutEx.Message), CancellationToken.None).ConfigureAwait(false);
            writer.TryComplete(timeoutEx);
        }
        catch (System.Exception ex)
        {
            var wrapped = ex is TransportException or TimeoutException
                ? ex
                : new TransportException($"Error reading response stream from \"{_finalUri}\": {ex.Message}", ex);
            _error = wrapped.Message;
            _totalTimeSeconds ??= Stopwatch.GetElapsedTime(_startTimestamp).TotalSeconds;
            await writer.WriteAsync(Chunk.Failure(offset, wrapped.Message), CancellationToken.None).ConfigureAwait(false);
            writer.TryComplete(wrapped);
        }
    }

    public async ValueTask<int> GetStatusCodeAsync(CancellationToken cancellationToken = default)
    {
        var response = await WaitForHeadersAsync(cancellationToken).ConfigureAwait(false);
        return (int)response.StatusCode;
    }

    public async ValueTask<IReadOnlyDictionary<string, IReadOnlyList<string>>> GetHeadersAsync(
        bool throwOnError = true,
        CancellationToken cancellationToken = default)
    {
        var response = await WaitForHeadersAsync(cancellationToken).ConfigureAwait(false);
        if (throwOnError)
        {
            ThrowIfHttpError((int)response.StatusCode);
        }
        return _normalizedHeaders!;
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
        var response = await WaitForHeadersAsync(cancellationToken).ConfigureAwait(false);
        var status = (int)response.StatusCode;

        byte[] bytes;
        lock (_stateLock)
        {
            if (_cachedBytes is not null)
            {
                bytes = _cachedBytes;
                if (throwOnError)
                {
                    ThrowIfHttpError(status);
                }
                return bytes;
            }

            if (_bodyConsumed && (_options.Buffer ?? true) == false)
            {
                throw new TransportException("Response content has already been consumed and buffering is disabled.");
            }
        }

        using var ms = new MemoryStream();
        await foreach (var chunk in StreamChunksAsync(null, cancellationToken).ConfigureAwait(false))
        {
            if (chunk.IsTimeout)
            {
                throw new TimeoutException(chunk.Error ?? "Response stream timed out.");
            }
            if (!chunk.Content.IsEmpty)
            {
                ms.Write(chunk.Content.Span);
            }
        }

        lock (_stateLock)
        {
            bytes = _cachedBytes ?? ms.ToArray();
        }

        if (throwOnError)
        {
            ThrowIfHttpError(status);
        }

        return bytes;
    }

    public async ValueTask<T> ToObjectAsync<T>(
        bool throwOnError = true,
        JsonSerializerOptions? serializerOptions = null,
        CancellationToken cancellationToken = default)
    {
        var json = await GetContentAsync(throwOnError, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new DecodingException("Response body is empty and cannot be decoded as JSON.");
        }

        try
        {
            var result = JsonSerializer.Deserialize<T>(json, serializerOptions ?? _jsonOptions);
            if (result is null)
            {
                throw new DecodingException($"JSON payload deserialized to null for target type '{typeof(T).Name}'.");
            }
            return result;
        }
        catch (JsonException jex)
        {
            throw new DecodingException($"Failed to decode JSON response from \"{_finalUri}\": {jex.Message}", jex);
        }
    }

    public async ValueTask<JsonDocument> ToJsonDocumentAsync(
        bool throwOnError = true,
        CancellationToken cancellationToken = default)
    {
        var bytes = await GetContentBytesAsync(throwOnError, cancellationToken).ConfigureAwait(false);
        if (bytes.Length == 0)
        {
            throw new DecodingException("Response body is empty and cannot be parsed as JsonDocument.");
        }

        try
        {
            return JsonDocument.Parse(bytes);
        }
        catch (JsonException jex)
        {
            throw new DecodingException($"Failed to parse JsonDocument from \"{_finalUri}\": {jex.Message}", jex);
        }
    }

    public async IAsyncEnumerable<IChunk> StreamChunksAsync(
        TimeSpan? timeout,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await WaitForHeadersAsync(cancellationToken).ConfigureAwait(false);

        byte[]? cachedSnapshot;
        ChannelReader<IChunk>? reader = null;
        lock (_stateLock)
        {
            cachedSnapshot = _cachedBytes;
            if (cachedSnapshot is null)
            {
                if (_bodyConsumed)
                {
                    throw new TransportException("Response stream has already been consumed.");
                }

                reader = _chunkChannel!.Reader;
            }
        }

        if (cachedSnapshot is not null)
        {
            yield return Chunk.First();
            if (cachedSnapshot.Length > 0)
            {
                yield return Chunk.Data(cachedSnapshot, cachedSnapshot.Length);
            }
            yield return Chunk.Last(cachedSnapshot.Length);
            yield break;
        }

        while (true)
        {
            if (timeout is { } slice && slice > TimeSpan.Zero && slice != System.Threading.Timeout.InfiniteTimeSpan)
            {
                using var sliceCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                sliceCts.CancelAfter(slice);
                var hasData = false;
                var timedOut = false;

                try
                {
                    hasData = await reader!.WaitToReadAsync(sliceCts.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && sliceCts.IsCancellationRequested)
                {
                    timedOut = true;
                }

                if (timedOut)
                {
                    yield return Chunk.Timeout(0, $"No chunk received within {slice.TotalMilliseconds:F0}ms.");
                    continue;
                }

                if (!hasData)
                {
                    break;
                }
            }
            else
            {
                if (!await reader!.WaitToReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    break;
                }
            }

            while (reader!.TryRead(out var chunk))
            {
                yield return chunk;
                if (chunk.IsLast)
                {
                    yield break;
                }
            }
        }
    }

    public void Cancel()
    {
        lock (_stateLock)
        {
            if (_canceled)
            {
                return;
            }
            _canceled = true;
        }

        try
        {
            _responseCts.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    public object? GetInfo(string? type = null)
    {
        var httpCode = _rawMessage is not null ? (int)_rawMessage.StatusCode : 0;
        if (type is not null)
        {
            return type switch
            {
                "http_code" => httpCode,
                "response_headers" => _normalizedHeaders ?? new Dictionary<string, IReadOnlyList<string>>(),
                "url" => _finalUri.ToString(),
                "original_url" => _initialUri.ToString(),
                "http_method" => _finalMethod,
                "start_time" => _startTime,
                "total_time" => _totalTimeSeconds ?? Stopwatch.GetElapsedTime(_startTimestamp).TotalSeconds,
                "redirect_count" => _redirectCount,
                "redirect_url" => _redirectCount > 0 ? _finalUri.ToString() : null,
                "error" => _error,
                "canceled" => _canceled,
                "user_data" => _options.UserData,
                _ => null
            };
        }

        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["http_code"] = httpCode,
            ["response_headers"] = _normalizedHeaders ?? new Dictionary<string, IReadOnlyList<string>>(),
            ["url"] = _finalUri.ToString(),
            ["original_url"] = _initialUri.ToString(),
            ["http_method"] = _finalMethod,
            ["start_time"] = _startTime,
            ["total_time"] = _totalTimeSeconds ?? Stopwatch.GetElapsedTime(_startTimestamp).TotalSeconds,
            ["redirect_count"] = _redirectCount,
            ["redirect_url"] = _redirectCount > 0 ? _finalUri.ToString() : null,
            ["error"] = _error,
            ["canceled"] = _canceled,
            ["user_data"] = _options.UserData,
        };
    }

    private async Task<HttpResponseMessage> WaitForHeadersAsync(CancellationToken cancellationToken)
    {
        if (_headersTcs.Task.IsCompletedSuccessfully)
        {
            return _headersTcs.Task.Result;
        }

        return await _headersTcs.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    private void ThrowIfHttpError(int statusCode)
    {
        if (statusCode is >= 300 and < 400)
        {
            throw new RedirectionException(this, statusCode);
        }
        if (statusCode is >= 400 and < 500)
        {
            throw new ClientException(this, statusCode);
        }
        if (statusCode >= 500)
        {
            throw new ServerException(this, statusCode);
        }
    }

    private void NotifyProgress(long dlNow, long dlSize)
    {
        if (_options.OnProgress is { } callback)
        {
            var info = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["url"] = _finalUri.ToString(),
                ["http_code"] = _rawMessage is not null ? (int)_rawMessage.StatusCode : 0,
            };
            callback(dlNow, dlSize, info);
        }
    }

    private static bool IsRedirectStatus(int status) => status is 301 or 302 or 303 or 307 or 308;

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> ExtractNormalizedHeaders(HttpResponseMessage response)
    {
        var dict = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var header in response.Headers)
        {
            var key = header.Key.ToLowerInvariant();
            if (!dict.TryGetValue(key, out var list))
            {
                list = new List<string>();
                dict[key] = list;
            }
            list.AddRange(header.Value);
        }

        foreach (var header in response.Content.Headers)
        {
            var key = header.Key.ToLowerInvariant();
            if (!dict.TryGetValue(key, out var list))
            {
                list = new List<string>();
                dict[key] = list;
            }
            list.AddRange(header.Value);
        }

        return dict.ToDictionary(
            kv => kv.Key,
            kv => (IReadOnlyList<string>)kv.Value.AsReadOnly(),
            StringComparer.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;
        Cancel();
        _rawMessage?.Dispose();
        lock (_stateLock)
        {
            _bufferStream?.Dispose();
            _bufferStream = null;
        }
        _responseCts.Dispose();
    }

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
