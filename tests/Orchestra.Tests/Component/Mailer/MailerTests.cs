using Orchestra.Component.Mailer;
using Orchestra.Component.Mailer.Event;
using Orchestra.Component.Mailer.EventListener;
using Orchestra.Component.Mailer.Exception;
using Orchestra.Component.Mailer.Transport;
using Orchestra.Contracts.EventDispatcher;
using Orchestra.Contracts.Mailer;
using Xunit;

namespace Orchestra.Tests.Component.Mailer;

public class MailerTests
{
    private static Email CreateSampleEmail() => new Email()
        .From("noreply@orchestra.dev")
        .To("ada@orchestra.dev")
        .Subject("Welcome")
        .Text("Hello Ada!");

    [Fact]
    public async Task SendAsync_NullDsn_RecordsEmailSilently()
    {
        var mailer = new DsnMailer("null://null");
        var email = CreateSampleEmail();

        await mailer.SendAsync(email);

        Assert.Single(mailer.SentEmails);
        Assert.Same(email, mailer.SentEmails[0]);
    }

    [Fact]
    public async Task SendAsync_LogDsn_LogsMessageAndRecordsEmail()
    {
        var logs = new List<string>();
        var mailer = new DsnMailer("log://default", logs.Add);
        var email = CreateSampleEmail();

        await mailer.SendAsync(email);

        Assert.Single(logs);
        Assert.Contains("ada@orchestra.dev", logs[0]);
        Assert.Contains("Welcome", logs[0]);
        Assert.Single(mailer.SentEmails);
    }

    [Fact]
    public async Task SendAsync_UnsupportedScheme_ThrowsUnsupportedSchemeException()
    {
        var mailer = new DsnMailer("ftp://localhost");
        var ex = await Assert.ThrowsAsync<UnsupportedSchemeException>(() => mailer.SendAsync(CreateSampleEmail()));
        Assert.IsAssignableFrom<IMailerException>(ex);
        Assert.Equal("ftp://localhost", ex.Dsn);
    }

    [Fact]
    public void Dsn_FromString_ParsesCredentialsHostPortAndOptionsWithInvariantCulture()
    {
        var dsn = Dsn.FromString("smtp://user%40org:p%3Ass%40word@mail.orchestra.dev:2525?tls=0&timeout=15");

        Assert.Equal("smtp", dsn.Scheme);
        Assert.Equal("user@org", dsn.User);
        Assert.Equal("p:ss@word", dsn.Password);
        Assert.Equal("mail.orchestra.dev", dsn.Host);
        Assert.Equal(2525, dsn.Port);
        Assert.False(dsn.GetBoolOption("tls", true));
        Assert.Equal(15, dsn.GetIntOption("timeout"));
    }

    [Fact]
    public void Envelope_Create_DeduplicatesRecipientsAndPrefersReturnPathForSender()
    {
        var email = new Email()
            .From("from@orchestra.dev")
            .Sender(new Address("sender@orchestra.dev"))
            .ReturnPath(new Address("bounce@orchestra.dev"))
            .To("ada@orchestra.dev", "ADA@orchestra.dev")
            .Cc(new Address("grace@orchestra.dev"))
            .Bcc(new Address("ada@orchestra.dev"), new Address("alan@orchestra.dev"));

        var envelope = Envelope.Create(email);

        Assert.Equal("bounce@orchestra.dev", envelope.Sender.Email);
        Assert.Equal(3, envelope.Recipients.Count);
        Assert.Contains(envelope.Recipients, r => r.Email == "ada@orchestra.dev");
        Assert.Contains(envelope.Recipients, r => r.Email == "grace@orchestra.dev");
        Assert.Contains(envelope.Recipients, r => r.Email == "alan@orchestra.dev");
    }

    [Fact]
    public void SmtpTransport_BuildMailMessage_IncludesMultipartAlternativeAndHidesBccHeaders()
    {
        var email = new Email()
            .From(new Address("noreply@orchestra.dev", "Orchestra"))
            .To("ada@orchestra.dev")
            .Bcc("secret@orchestra.dev")
            .Subject("Dual Body")
            .Text("Plain text")
            .Html("<p>HTML body</p>")
            .Attach("col1,col2", "report.csv", "text/csv");

        var envelope = Envelope.Create(email);
        using var mail = SmtpTransport.BuildMailMessage(email, envelope, "msg-1@orchestra.dev");

        Assert.Equal(2, mail.AlternateViews.Count);
        Assert.Single(mail.To);
        Assert.Single(mail.Bcc);
        Assert.Equal("secret@orchestra.dev", mail.Bcc[0].Address);
        Assert.Single(mail.Attachments);
        Assert.Equal("<msg-1@orchestra.dev>", mail.Headers["Message-ID"]);
    }

    [Fact]
    public async Task FailoverTransport_FallsBackAndRecoversAfterRetryPeriod()
    {
        var clock = new ManualTimeProvider(DateTimeOffset.UtcNow);
        var primary = new SwitchableTransport { ShouldThrow = true };
        var backup = new SwitchableTransport { ShouldThrow = false };
        var failover = new FailoverTransport([primary, backup], retryPeriod: TimeSpan.FromSeconds(30), timeProvider: clock);

        // Primary fails -> fails over to backup
        var sent = await failover.SendAsync(CreateSampleEmail());
        Assert.NotNull(sent);
        Assert.Single(backup.Sent);

        // Primary recovers, but stays marked dead until retryPeriod elapses; if backup fails now, all transports fail
        primary.ShouldThrow = false;
        backup.ShouldThrow = true;
        await Assert.ThrowsAsync<TransportException>(() => failover.SendAsync(CreateSampleEmail()));

        // After retryPeriod elapses, primary is probed again and succeeds
        clock.Advance(TimeSpan.FromSeconds(31));
        await failover.SendAsync(CreateSampleEmail());
        Assert.Single(primary.Sent);
    }


    [Fact]
    public async Task RoundRobinTransport_DistributesMessagesAcrossTransports()
    {
        var t1 = new InMemoryTransport();
        var t2 = new InMemoryTransport();
        var rr = new RoundRobinTransport([t1, t2]);

        await rr.SendAsync(CreateSampleEmail());
        await rr.SendAsync(CreateSampleEmail());
        await rr.SendAsync(CreateSampleEmail());

        Assert.Equal(2, t1.SentMessages.Count);
        Assert.Single(t2.SentMessages);
    }

    [Fact]
    public async Task Transport_FromDsn_SupportsNestedFailoverAndRoundRobin()
    {
        var transport = Transport.FromDsn("failover(roundrobin(null://a memory://b) log://c)");
        Assert.IsType<FailoverTransport>(transport);

        var sent = await transport.SendAsync(CreateSampleEmail());
        Assert.NotNull(sent);
    }

    [Fact]
    public async Task Mailer_DispatchesEventsAndSupportsRejection()
    {
        var dispatcher = new RecordingDispatcher();
        var loggerListener = new MessageLoggerListener();
        dispatcher.Subscribe<SentMessageEvent>(e => loggerListener.OnSentMessage(e));
        dispatcher.Subscribe<FailedMessageEvent>(e => loggerListener.OnFailedMessage(e));

        var memory = new InMemoryTransport();
        var mailer = new Orchestra.Component.Mailer.Mailer(memory, dispatcher);

        await mailer.SendAsync(CreateSampleEmail());
        Assert.Single(loggerListener.SentMessages);

        dispatcher.Subscribe<MessageEvent>(e => e.Reject("Blocked by policy"));
        var ex = await Assert.ThrowsAsync<LogicException>(() => mailer.SendAsync(CreateSampleEmail()));
        Assert.Contains("Blocked by policy", ex.Message);
    }

    private sealed class ManualTimeProvider(DateTimeOffset start) : TimeProvider
    {
        private DateTimeOffset _now = start;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan delta) => _now += delta;
    }

    private sealed class SwitchableTransport : ITransport
    {
        public bool ShouldThrow { get; set; } = true;
        public List<Email> Sent { get; } = [];

        public Task<SentMessage?> SendAsync(Email email, Envelope? envelope = null, CancellationToken cancellationToken = default)
        {
            if (ShouldThrow)
            {
                throw new TransportException("SMTP down");
            }

            Sent.Add(email);
            return Task.FromResult<SentMessage?>(new SentMessage(email, envelope ?? Envelope.Create(email)));
        }
    }

    private sealed class RecordingDispatcher : IEventDispatcher
    {
        private readonly Dictionary<Type, List<Func<object, Task>>> _handlers = [];

        public void Subscribe<TEvent>(Action<TEvent> handler) where TEvent : class
        {
            if (!_handlers.TryGetValue(typeof(TEvent), out var list))
            {
                list = [];
                _handlers[typeof(TEvent)] = list;
            }

            list.Add(e =>
            {
                handler((TEvent)e);
                return Task.CompletedTask;
            });
        }

        public async Task<TEvent> DispatchAsync<TEvent>(
            TEvent @event,
            CancellationToken cancellationToken = default) where TEvent : class
        {
            if (_handlers.TryGetValue(typeof(TEvent), out var list))
            {
                foreach (var handler in list.ToArray())
                {
                    await handler(@event).ConfigureAwait(false);
                }
            }

            return @event;
        }
    }
}
