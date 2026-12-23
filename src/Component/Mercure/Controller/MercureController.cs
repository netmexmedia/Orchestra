using System.Text;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Routing.Attribute;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Mercure.Controller;

[AsController]
public class MercureController(InMemoryHub hub)
{
    [Route("/.well-known/mercure", methods: ["GET"])]
    public async Task<Response> Subscribe(Request request, CancellationToken cancellationToken)
    {
        var topic = request.Query.Get<string>("topic") ?? "*";
        var sb = new StringBuilder();

        // Collect up to 1 update (or timeout after 15s for buffered HTTP responses)
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(15));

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
                break; // Flush SSE frame cleanly
            }
        }
        catch (OperationCanceledException)
        {
            sb.AppendLine(": keepalive\n");
        }

        return new Response(sb.ToString(), 200, new Dictionary<string, object?>
        {
            ["Content-Type"] = "text/event-stream; charset=utf-8",
            ["Cache-Control"] = "no-cache",
            ["X-Accel-Buffering"] = "no"
        });
    }
}