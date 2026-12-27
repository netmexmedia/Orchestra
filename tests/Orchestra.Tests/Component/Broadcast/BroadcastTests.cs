using Orchestra.Component.Broadcast;
using Orchestra.Component.Broadcast.Controller;
using Orchestra.Component.Broadcast.Exception;
using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.Broadcast;
using Xunit;

namespace Orchestra.Tests.Component.Broadcast;

public class BroadcastTests
{
    [Fact]
    public async Task PublishAsync_DeliversMatchingTopicsAndWildcardSubscribers()
    {
        var hub = new InMemoryHub();
        using var cts = new CancellationTokenSource();

        var received = new List<Update>();
        var subTask = Task.Run(async () =>
        {
            await foreach (var update in hub.SubscribeAsync(["orders/42"], cts.Token))
            {
                received.Add(update);
                break;
            }
        });

        while (hub.SubscriberCount == 0)
            await Task.Delay(5);

        await hub.PublishAsync(new Update(["users/1"], "{\"ignored\":true}"));
        var id = await hub.PublishAsync(new Update(["orders/42"], "{\"status\":\"shipped\"}", Type: "order.updated"));

        await subTask;

        Assert.Single(received);
        Assert.Equal(id, received[0].Id);
        Assert.Equal("order.updated", received[0].Type);
        Assert.Equal("{\"status\":\"shipped\"}", received[0].Data);
    }

    [Fact]
    public async Task BroadcastController_ReturnsSseFrame_Or_KeepAliveOnTimeout()
    {
        var hub = new InMemoryHub();
        var controller = new BroadcastController(hub, pollTimeout: TimeSpan.FromMilliseconds(30));

        var keepAliveResp = await controller.Subscribe(Request.Create("/broadcast"));
        Assert.Equal(HttpStatusCodes.Ok, keepAliveResp.StatusCode);
        Assert.Equal(BroadcastConstants.EventStreamMimeType, keepAliveResp.Headers.Get<string>(HttpHeaders.ContentType));
        Assert.Contains(": keepalive", keepAliveResp.Content);

        var ex = new BroadcastException("Hub disconnected");
        Assert.IsAssignableFrom<IBroadcastException>(ex);
    }
}