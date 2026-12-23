using Orchestra.Component.Clock;
using Orchestra.Component.Mailer;
using Orchestra.Component.Mercure;
using Orchestra.Component.Notifier;
using Orchestra.Component.Notifier.Channel;
using Orchestra.Contracts.Mercure;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Tests;

public class MercureAndMessagingComponentsTests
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

    [Fact]
    public void MockClock_AdvancesDeterministically()
    {
        var start = new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
        var clock = new MockClock(start);

        clock.Advance(TimeSpan.FromMinutes(45));

        Assert.Equal(start.AddMinutes(45), clock.Now);
    }

    [Fact]
    public async Task ChannelNotifier_DispatchesAcrossConfiguredChannels()
    {
        var mailer = new DsnMailer("null://null");
        var notifier = new ChannelNotifier([
            new EmailChannel(mailer),
            new WebhookChatChannel(webhookUrl: null)
        ]);

        var notification = new Notification("System Alert", "email", "chat")
            .WithContent("Deployment finished.")
            .WithImportance("high");

        await notifier.SendAsync(notification, new Recipient("ops@orchestra.dev"));
    }
}