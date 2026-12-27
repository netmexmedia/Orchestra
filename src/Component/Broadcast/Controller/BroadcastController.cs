using System.Text;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Routing.Attribute;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Broadcast.Controller;

[AsController]
public class BroadcastController(InMemoryHub hub, TimeSpan? pollTimeout = null)
{
    private readonly TimeSpan _pollTimeout = pollTimeout ?? TimeSpan.FromSeconds(BroadcastConstants.DefaultPollTimeoutSeconds);

    [Route(BroadcastConstants.EndpointPath, methods: [HttpMethods.Get])]
    public async Task<Response> Subscribe(Request request, CancellationToken cancellationToken = default)
    {
        var topic = request.Query.Get<string>(BroadcastConstants.TopicQueryParam) ?? BroadcastConstants.WildcardTopic;
        var sb = new StringBuilder();

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(_pollTimeout);

        try
        {
            await foreach (var update in hub.SubscribeAsync([topic], timeoutCts.Token))
            {
                if (!string.IsNullOrEmpty(update.Id))
                    sb.AppendLine($"id: {update.Id}");
                if (!string.IsNullOrEmpty(update.Type))
                    sb.AppendLine($"event: {update.Type}");

                foreach (var line in update.Data.Split('\n'))
                    sb.AppendLine($"data: {line.TrimEnd('\r')}");

                sb.AppendLine();
                break;
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            sb.AppendLine(BroadcastConstants.KeepAliveFrame);
        }

        return new Response(sb.ToString(), HttpStatusCodes.Ok, new Dictionary<string, object?>
        {
            [HttpHeaders.ContentType] = BroadcastConstants.EventStreamMimeType,
            [HttpHeaders.CacheControl] = BroadcastConstants.NoCacheControl,
            [BroadcastConstants.AccelBufferingHeader] = BroadcastConstants.AccelBufferingDisabled
        });
    }
}
