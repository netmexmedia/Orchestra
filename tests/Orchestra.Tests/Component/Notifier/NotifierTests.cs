using System.Net;
using System.Text;
using Orchestra.Component.Notifier;
using Orchestra.Component.Notifier.Channel;
using Orchestra.Component.Notifier.Event;
using Orchestra.Component.Notifier.Exception;
using Orchestra.Component.Notifier.Transport;
using Orchestra.Contracts.Notifier;
using Dsn = Orchestra.Component.Notifier.Transport.Dsn;
using FailoverTransport = Orchestra.Component.Notifier.Transport.FailoverTransport;
using InMemoryMailerTransport = Orchestra.Component.Mailer.Transport.InMemoryTransport;
using InMemoryNotifierTransport = Orchestra.Component.Notifier.Transport.InMemoryTransport;
using RoundRobinTransport = Orchestra.Component.Notifier.Transport.RoundRobinTransport;
using Transport = Orchestra.Component.Notifier.Transport.Transport;
using Transports = Orchestra.Component.Notifier.Transport.Transports;

namespace Orchestra.Tests.Component.Notifier;

public class NotifierTests
{
    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            handler(request, cancellationToken);
    }

    private sealed class FailingTransport(string name = "failing://default") : ITransport
    {
        public string Name => name;
        public bool Supports(IMessage message) => true;
        public Task<SentMessage?> SendAsync(IMessage message, CancellationToken cancellationToken = default) =>
            throw new TransportException($"Simulated failure on {name}", message);
    }

    [Fact]
    public void Notification_FluentBuilders_And_ChannelDeduplication_Work()
    {
        var ex = new InvalidOperationException("Disk full");
        var notification = new Notification("Server Alert")
            .WithImportance("HIGH")
            .WithEmoji("🚨")
            .WithException(ex)
            .WithChannels("email", "EMAIL", "chat");

        Assert.Equal("Server Alert", notification.Subject);
        Assert.Equal("Disk full", notification.Content);
        Assert.Equal("high", notification.Importance);
        Assert.Equal("🚨", notification.Emoji);
        Assert.Same(ex, notification.Exception);
        Assert.Equal(["email", "chat"], notification.Channels);
    }

    [Fact]
    public async Task Notifier_UsesChannelPolicy_WhenNotificationChannelsAreEmpty()
    {
        var mailerTransport = new InMemoryMailerTransport();
        var mailer = new Orchestra.Component.Mailer.Mailer(mailerTransport);
        var notifierTransport = new InMemoryNotifierTransport();
        var chatter = new Chatter(notifierTransport);
        var texter = new Texter(notifierTransport);

        var notifier = new Orchestra.Component.Notifier.Notifier(
        [
            new EmailChannel(mailer),
            new ChatChannel(chatter),
            new SmsChannel(texter)
        ]);

        var urgent = new Notification("Outage").WithContent("Database down").WithImportance(NotificationImportance.Urgent);
        var recipient = new Recipient("ops@orchestra.dev", "+31612345678");

        await notifier.SendAsync(urgent, recipient);

        Assert.Single(mailerTransport.SentEmails);
        Assert.Equal(2, notifierTransport.Messages.Count);
        Assert.Contains(notifierTransport.Messages, m => m is ChatMessage);
        Assert.Contains(notifierTransport.Messages, m => m is SmsMessage);
    }

    [Fact]
    public async Task Notifier_ValidatesAllChannelsFailFast_BeforeDispatchingAny()
    {
        var mailerTransport = new InMemoryMailerTransport();
        var mailer = new Orchestra.Component.Mailer.Mailer(mailerTransport);
        var notifier = new Orchestra.Component.Notifier.Notifier([new EmailChannel(mailer)]);

        var notification = new Notification("Test", "email", "nonexistent");
        var recipient = Recipient.FromEmail("user@orchestra.dev");

        var ex = await Assert.ThrowsAsync<ChannelNotFoundException>(() => notifier.SendAsync(notification, recipient));
        Assert.Equal("nonexistent", ex.ChannelName);
        Assert.Empty(mailerTransport.SentEmails);
    }

    [Fact]
    public void Notifier_RejectsDuplicateChannelNames()
    {
        var mailer = new Orchestra.Component.Mailer.Mailer(new InMemoryMailerTransport());
        Assert.Throws<InvalidArgumentException>(() =>
            new Orchestra.Component.Notifier.Notifier([new EmailChannel(mailer), new EmailChannel(mailer)]));
    }

    [Fact]
    public async Task Notifier_SkipsChannelsThatDoNotSupportRecipient()
    {
        var mailerTransport = new InMemoryMailerTransport();
        var mailer = new Orchestra.Component.Mailer.Mailer(mailerTransport);
        var notifierTransport = new InMemoryNotifierTransport();
        var texter = new Texter(notifierTransport);

        var notifier = new Orchestra.Component.Notifier.Notifier(
        [
            new EmailChannel(mailer),
            new SmsChannel(texter)
        ]);

        var emailOnlyRecipient = Recipient.FromEmail("alice@orchestra.dev");
        var notification = new Notification("Welcome", "email", "sms").WithContent("Hello!");

        await notifier.SendAsync(notification, emailOnlyRecipient);

        Assert.Single(mailerTransport.SentEmails);
        Assert.Empty(notifierTransport.Messages);
    }

    [Fact]
    public async Task BrowserChannel_Stores_Flushes_And_ResetsNotifications()
    {
        var browser = new BrowserChannel();
        var notifier = new Orchestra.Component.Notifier.Notifier([browser]);
        var notification = new Notification("Saved", "browser").WithContent("Profile updated").WithImportance(NotificationImportance.Low);

        await notifier.SendAsync(notification, NoRecipient.Instance);
        Assert.Single(browser.Notifications);
        Assert.Equal("Saved", browser.Notifications[0].Subject);

        var flushed = browser.Flush();
        Assert.Single(flushed);
        Assert.Empty(browser.Notifications);

        await notifier.SendAsync(notification, NoRecipient.Instance);
        browser.Reset();
        Assert.Empty(browser.Notifications);
    }

    [Fact]
    public async Task Chatter_And_Texter_DispatchLifecycleEvents_And_SupportRejection()
    {
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        var transport = new InMemoryNotifierTransport();
        var chatter = new Chatter(transport, dispatcher);

        var sentEvents = 0;
        dispatcher.AddListener<SentMessageEvent>(_ => sentEvents++);

        var sent = await chatter.SendAsync(new ChatMessage("Deploy started"));
        Assert.NotNull(sent);
        Assert.Equal(1, sentEvents);
        Assert.Single(transport.Messages);

        // Reject via MessageEvent
        dispatcher.AddListener<MessageEvent>(e => e.IsRejected = true);
        var rejected = await chatter.SendAsync(new ChatMessage("Should not send"));
        Assert.Null(rejected);
        Assert.Single(transport.Messages);
    }

    [Fact]
    public async Task Texter_DispatchesFailedMessageEvent_And_RejectsUnsupportedMessageType()
    {
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        var texter = new Texter(new FailingTransport(), dispatcher);

        FailedMessageEvent? captured = null;
        dispatcher.AddListener<FailedMessageEvent>(e => captured = e);

        await Assert.ThrowsAsync<TransportException>(() => texter.SendAsync(new SmsMessage("+31600000000", "Ping")));
        Assert.NotNull(captured);

        await Assert.ThrowsAsync<UnsupportedMessageTypeException>(() => texter.SendAsync(new ChatMessage("Wrong type")));
    }

    [Fact]
    public void Dsn_ParsesCredentials_Port_Path_And_Options()
    {
        var input = "slack://user:secret%20token@slack.com" + ":8443" + "/services/T00/B00" + "?channel=alerts&scheme=https";
        var dsn = Dsn.FromString(input);

        Assert.Equal("slack", dsn.Scheme);
        Assert.Equal("slack.com", dsn.Host);
        Assert.Equal("user", dsn.User);
        Assert.Equal("secret token", dsn.Password);
        Assert.Equal(8443, dsn.Port);
        Assert.Equal("/services/T00/B00", dsn.Path);
        Assert.Equal("alerts", dsn.GetOption("channel"));
        Assert.Equal("https", dsn.GetOption("scheme"));
    }

    [Fact]
    public async Task WebhookTransport_PostsJsonWithBearerToken_And_HandlesHttpErrors()
    {
        string? capturedAuth = null;
        string? capturedBody = null;
        var respondOk = true;

        using var client = new System.Net.Http.HttpClient(new StubHttpMessageHandler(async (req, ct) =>
        {
            capturedAuth = req.Headers.Authorization?.ToString();
            capturedBody = await req.Content!.ReadAsStringAsync(ct);

            if (!respondOk)
            {
                return new HttpResponseMessage(HttpStatusCode.BadGateway)
                {
                    Content = new StringContent("Upstream error", Encoding.UTF8, "text/plain")
                };
            }

            var ok = new HttpResponseMessage(HttpStatusCode.OK);
            ok.Headers.Add("X-Message-Id", "msg-123");
            return ok;
        }));

        var factory = new WebhookTransportFactory(client);
        var transport = factory.Create("webhook://my-secret@example.com");

        var sent = await transport.SendAsync(new ChatMessage("Build green"));
        Assert.NotNull(sent);
        Assert.Equal("msg-123", sent.MessageId);
        Assert.Equal("Bearer my-secret", capturedAuth);
        Assert.Contains("Build green", capturedBody);

        respondOk = false;
        var error = await Assert.ThrowsAsync<TransportException>(() => transport.SendAsync(new ChatMessage("Build red")));
        Assert.Equal(502, error.StatusCode);
    }

    [Fact]
    public async Task FailoverTransport_And_RoundRobinTransport_RouteMessagesResiliently()
    {
        var backup = new InMemoryNotifierTransport();
        var failover = new FailoverTransport([new FailingTransport("webhook://primary"), backup]);

        var sent = await failover.SendAsync(new ChatMessage("Failover check"));
        Assert.NotNull(sent);
        Assert.Single(backup.Messages);

        var t1 = new InMemoryNotifierTransport();
        var t2 = new InMemoryNotifierTransport();
        var rr = new RoundRobinTransport([t1, t2]);

        await rr.SendAsync(new ChatMessage("First"));
        await rr.SendAsync(new ChatMessage("Second"));

        Assert.Single(t1.Messages);
        Assert.Single(t2.Messages);
    }

    [Fact]
    public async Task TransportFactory_ParsesCompositeFailoverAndRoundRobinDsns()
    {
        var transport = Transport.FromDsn("failover(roundrobin(null://null && inmemory://default) || null://null)");
        var sent = await transport.SendAsync(new ChatMessage("Composite DSN"));

        Assert.NotNull(sent);
        Assert.Equal("null://null", sent.Transport);
    }

    [Fact]
    public async Task Transports_RoutesByMessageTransportName_And_TraceableTransportRecordsEntries()
    {
        var primary = new TraceableTransport(new InMemoryNotifierTransport());
        var secondary = new TraceableTransport(new InMemoryNotifierTransport());

        var router = new Transports(new Dictionary<string, ITransport>
        {
            ["primary"] = primary,
            ["secondary"] = secondary
        });

        await router.SendAsync(new ChatMessage("Default route"));
        await router.SendAsync(new ChatMessage("Named route").WithTransport("secondary"));

        Assert.Single(primary.Entries);
        Assert.Single(secondary.Entries);

        primary.Reset();
        Assert.Empty(primary.Entries);
    }

    [Fact]
    public async Task WebhookChatChannel_SupportsLoggerFallback_And_HttpDelivery()
    {
        var logs = new List<string>();
        var logOnlyChannel = new WebhookChatChannel(logger: logs.Add);
        await logOnlyChannel.SendAsync(new Notification("Local notice").WithContent("All good"), Recipient.FromEmail("dev@orchestra.dev"));
        Assert.Single(logs);

        using var client = new System.Net.Http.HttpClient(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)
            {
                Content = new StringContent("Webhook down")
            })));

        var failingWebhookChannel = new WebhookChatChannel("https://example.test", client);
        var ex = await Assert.ThrowsAsync<NotifierTransportException>(() =>
            failingWebhookChannel.SendAsync(new Notification("Alert"), NoRecipient.Instance));
        Assert.Equal(500, ex.StatusCode);
    }
}
