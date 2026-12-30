using System.Collections.Concurrent;
using Orchestra.Component.Mailer.Transport;
using Orchestra.Contracts.EventDispatcher;
using Orchestra.Contracts.Mailer;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Mailer;

public sealed class DsnMailer : IMailer, IResettable
{
    private readonly ConcurrentQueue<Email> _sentEmails = new();
    private readonly Lazy<ITransport> _transport;
    private readonly IEventDispatcher? _eventDispatcher;

    public DsnMailer(
        string dsn = MailerConstants.DefaultDsn,
        Action<string>? logger = null,
        IEventDispatcher? eventDispatcher = null,
        TimeProvider? timeProvider = null)
    {
        _eventDispatcher = eventDispatcher;
        var effectiveDsn = string.IsNullOrWhiteSpace(dsn) ? MailerConstants.NullSchemePrefix + "default" : dsn;
        _transport = new Lazy<ITransport>(
            () => Transport.Transport.FromDsn(effectiveDsn, logger: logger, timeProvider: timeProvider),
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public DsnMailer(string dsn = MailerConstants.DefaultDsn)
        : this(dsn, null, null, null)
    {
    }

    public IReadOnlyList<Email> SentEmails => [.. _sentEmails];

    public async Task SendAsync(
        Email email,
        Envelope? envelope = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(email);

        var mailer = new Mailer(_transport.Value, _eventDispatcher);
        await mailer.SendAsync(email, envelope, cancellationToken).ConfigureAwait(false);
        _sentEmails.Enqueue(email);
    }

    public void ClearSentEmails()
    {
        while (_sentEmails.TryDequeue(out _))
        {
        }
    }

    public void Reset()
    {
        ClearSentEmails();
        if (_transport.IsValueCreated && _transport.Value is IResettable resettable)
        {
            resettable.Reset();
        }
    }
}