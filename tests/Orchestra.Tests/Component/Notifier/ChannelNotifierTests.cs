using Orchestra.Component.Mailer;
using Orchestra.Component.Notifier;
using Orchestra.Component.Notifier.Channel;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Tests.Component.Notifier;

public sealed class ChannelNotifierTests
{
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