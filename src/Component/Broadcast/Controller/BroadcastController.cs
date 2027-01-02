using System.Text;
using Orchestra.Component.Broadcast.Hub;
using Orchestra.Component.Broadcast.Jwt;
using Orchestra.Component.Broadcast.Sse;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Routing.Attribute;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Broadcast.Controller;

[AsController]
public class BroadcastController
{
    private readonly InMemoryHub _hub;
    private readonly BroadcastTokenValidator? _tokenValidator;
    private readonly TimeSpan _pollTimeout;
    private readonly TimeSpan _heartbeatInterval;

    public BroadcastController(
        InMemoryHub hub,
        TimeSpan? pollTimeout = null,
        BroadcastTokenValidator? tokenValidator = null,
        TimeSpan? heartbeatInterval = null)
    {
        _hub = hub ?? throw new ArgumentNullException(nameof(hub));
        _tokenValidator = tokenValidator;
        _pollTimeout = pollTimeout ?? TimeSpan.FromSeconds(BroadcastConstants.DefaultPollTimeoutSeconds);
        _heartbeatInterval = heartbeatInterval ?? TimeSpan.FromSeconds(BroadcastConstants.DefaultHeartbeatIntervalSeconds);
    }

    [Route(BroadcastConstants.EndpointPath, methods: [HttpMethods.Get])]
    public async Task<Response> Subscribe(Request request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var topics = ResolveRequestedTopics(request);
        var lastEventId = ResolveLastEventId(request);
        var authorizedTopics = ResolveAuthorizedTopics(request, out var hasInvalidToken);

        if (hasInvalidToken)
        {
            return new Response(
                "Invalid broadcast authorization token.",
                HttpStatusCodes.Unauthorized,
                new Dictionary<string, object?> { [HttpHeaders.ContentType] = "text/plain; charset=utf-8" });
        }

        if (IsStreamingRequest(request))
            return CreateStreamingResponse(topics, lastEventId, authorizedTopics, cancellationToken);

        var sb = new StringBuilder();
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(_pollTimeout);

        try
        {
            await foreach (var update in _hub.SubscribeAsync(topics, lastEventId, authorizedTopics, timeoutCts.Token))
            {
                sb.Append(SseEventFormatter.FormatUpdate(update));
                break;
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            sb.Append(BroadcastConstants.KeepAliveFrame).Append("\n\n");
        }

        return new Response(sb.ToString(), HttpStatusCodes.Ok, CreateSseHeaders());
    }

    private StreamedResponse CreateStreamingResponse(
        IReadOnlyList<string> topics,
        string? lastEventId,
        IReadOnlyList<string>? authorizedTopics,
        CancellationToken requestCancellationToken)
    {
        return new StreamedResponse(async (stream, ct) =>
        {
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(requestCancellationToken, ct);
            var token = linkedCts.Token;

            await using var enumerator = _hub
                .SubscribeAsync(topics, lastEventId, authorizedTopics, token)
                .GetAsyncEnumerator(token);

            Task<bool>? moveNextTask = null;

            try
            {
                while (!token.IsCancellationRequested)
                {
                    moveNextTask ??= enumerator.MoveNextAsync().AsTask();
                    var heartbeatTask = Task.Delay(_heartbeatInterval, token);

                    var completed = await Task.WhenAny(moveNextTask, heartbeatTask).ConfigureAwait(false);
                    if (completed == moveNextTask)
                    {
                        bool hasNext;
                        try
                        {
                            hasNext = await moveNextTask.ConfigureAwait(false);
                        }
                        catch (OperationCanceledException)
                        {
                            break;
                        }
                        finally
                        {
                            moveNextTask = null;
                        }

                        if (!hasNext)
                            break;

                        var payload = Encoding.UTF8.GetBytes(SseEventFormatter.FormatUpdate(enumerator.Current));
                        await stream.WriteAsync(payload, token).ConfigureAwait(false);
                        await stream.FlushAsync(token).ConfigureAwait(false);
                    }
                    else
                    {
                        if (token.IsCancellationRequested)
                            break;

                        var keepAlive = Encoding.UTF8.GetBytes($"{BroadcastConstants.KeepAliveFrame}\n\n");
                        await stream.WriteAsync(keepAlive, token).ConfigureAwait(false);
                        await stream.FlushAsync(token).ConfigureAwait(false);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Normal stream termination when client disconnects or request cancels
            }
            finally
            {
                if (moveNextTask is not null)
                {
                    try
                    {
                        await moveNextTask.ConfigureAwait(false);
                    }
                    catch
                    {
                        // Drain in-flight MoveNextAsync before IAsyncDisposable.DisposeAsync runs
                    }
                }
            }
        }, HttpStatusCodes.Ok, CreateSseHeaders());
    }

    private static IReadOnlyList<string> ResolveRequestedTopics(Request request)
    {
        var rawTopic = request.Query.Get(BroadcastConstants.TopicQueryParam);
        if (rawTopic is null)
            return [BroadcastConstants.WildcardTopic];

        if (rawTopic is string single)
            return string.IsNullOrWhiteSpace(single) ? [BroadcastConstants.WildcardTopic] : [single];

        if (rawTopic is System.Collections.IEnumerable sequence)
        {
            var result = new List<string>();
            foreach (var item in sequence)
            {
                var str = item?.ToString();
                if (!string.IsNullOrWhiteSpace(str))
                    result.Add(str);
            }

            return result.Count == 0 ? [BroadcastConstants.WildcardTopic] : result;
        }

        var fallback = rawTopic.ToString();
        return string.IsNullOrWhiteSpace(fallback) ? [BroadcastConstants.WildcardTopic] : [fallback];
    }

    private static string? ResolveLastEventId(Request request)
    {
        var headerValue = request.Headers.Get<string>(BroadcastConstants.LastEventIdHeader);
        if (!string.IsNullOrWhiteSpace(headerValue))
            return headerValue;

        var queryValue = request.Query.Get<string>(BroadcastConstants.LastEventIdQueryParam);
        return string.IsNullOrWhiteSpace(queryValue) ? null : queryValue;
    }

    private IReadOnlyList<string>? ResolveAuthorizedTopics(Request request, out bool hasInvalidToken)
    {
        hasInvalidToken = false;
        if (_tokenValidator is null)
            return null;

        var rawToken = _tokenValidator.ExtractToken(request);
        if (rawToken is null)
            return null;

        if (!_tokenValidator.TryValidateRequest(request, out var claims) || claims is null)
        {
            hasInvalidToken = true;
            return null;
        }

        return claims.Subscribe;
    }

    private static bool IsStreamingRequest(Request request)
    {
        var streamParam = request.Query.Get<string>(BroadcastConstants.StreamQueryParam);
        return string.Equals(streamParam, "1", StringComparison.Ordinal) ||
               string.Equals(streamParam, "true", StringComparison.OrdinalIgnoreCase);
    }

    private static Dictionary<string, object?> CreateSseHeaders()
    {
        return new Dictionary<string, object?>
        {
            [HttpHeaders.ContentType] = BroadcastConstants.EventStreamMimeType,
            [HttpHeaders.CacheControl] = BroadcastConstants.NoCacheControl,
            [BroadcastConstants.AccelBufferingHeader] = BroadcastConstants.AccelBufferingDisabled
        };
    }
}
