using Orchestra.Component.Broadcast;
using Orchestra.Contracts.Broadcast;

namespace Orchestra.Tests.Component.Broadcast;

public sealed class InMemoryHubTests
{
    [Fact]
    public async Task InMemoryHub_DeliversUpdatesOnlyToSubscribedTopics()
    {
        var hub = new InMemoryHub();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));

        var received = new List<Update>();
        var subTask = Task.Run(async () =>
        {
            await foreach (var update in hub.SubscribeAsync(["posts/1"], cts.Token))
            {
                received.Add(update);
                break;
            }
        });

        await Task.Delay(25);
        await hub.PublishAsync(new Update("other/topic", """{"ignored":true}"""));
        await hub.PublishAsync(new Update("posts/1", """{"title":"Live"}""", type: "post.updated"));

        await subTask;

        Assert.Single(received);
        Assert.Equal("post.updated", received[0].Type);
        Assert.Contains("Live", received[0].Data);
    }
}