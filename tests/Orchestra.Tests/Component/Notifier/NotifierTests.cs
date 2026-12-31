using System.Net;
using Orchestra.Component.Mailer;
using Orchestra.Component.Notifier;
using Orchestra.Component.Notifier.Channel;
using Orchestra.Component.Notifier.Exception;
using Orchestra.Contracts.Notifier;
using Xunit;

namespace Orchestra.Tests.Component.Notifier;

public class NotifierTests
{
    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public string? LastBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastBody = request.Content is not null ? await request.Content.ReadAsStringAsync(cancellationToken) : null;
            return responder(request);
        }
    }

    [Fact]
    public async Task ChannelNotifier_DispatchesAcrossEmailAndChatChannels()
    {
        var mailer = new DsnMailer("null://null");
        var chatLogs = new List<string>();
        var notifier = new ChannelNotifier([
            new EmailChannel(mailer),
            new WebhookChatChannel(logger: chatLogs.Add)
        ]);

        var notification = new Notification("Server Alert", "email", "chat")
            .WithContent("CPU reached 95%")
            .WithImportance("urgent");
        var recipient = new Recipient("ops@orchestra.dev");

        await notifier.SendAsync(notification, recipient);

        Assert.Single(mailer.SentEmails);
        Assert.Equal("[URGENT] Server Alert", mailer.SentEmails[0].SubjectLine);
        Assert.Single(chatLogs);
        Assert.Contains("Server Alert", chatLogs[0]);
    }

    [Fact]
    public async Task WebhookChatChannel_PostsJsonPayload_WhenWebhookUrlConfigured()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using var httpClient = new System.Net.Http.HttpClient(handler);
        var channel = new WebhookChatChannel("https://example.test", httpClient);

        await channel.SendAsync(
            new Notification("Deploy", "chat").WithContent("v1.2.0 live"),
            new Recipient("dev@orchestra.dev"));

        Assert.NotNull(handler.LastBody);
        Assert.Contains("Deploy", handler.LastBody);
        Assert.Contains("v1.2.0 live", handler.LastBody);
    }

    [Fact]
    public async Task ChannelNotifier_UnknownChannel_ThrowsChannelNotFoundException()
    {
        var notifier = new ChannelNotifier([]);
        var notification = new Notification("Test", "sms").WithContent("Body");

        var ex = await Assert.ThrowsAsync<ChannelNotFoundException>(() => notifier.SendAsync(notification, new Recipient("a@b.c")));
        Assert.IsAssignableFrom<INotifierException>(ex);
        Assert.Equal("sms", ex.ChannelName);
    }
}
