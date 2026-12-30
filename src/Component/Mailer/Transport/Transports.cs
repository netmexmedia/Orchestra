using Orchestra.Component.Mailer.Exception;
using Orchestra.Contracts.Mailer;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Mailer.Transport;

public sealed class Transports : ITransport, IResettable
{
    private readonly Dictionary<string, ITransport> _transports;
    private readonly ITransport _defaultTransport;

    public Transports(IReadOnlyDictionary<string, ITransport> transports)
    {
        ArgumentNullException.ThrowIfNull(transports);
        if (transports.Count == 0)
        {
            throw new LogicException("Transports requires at least one named transport.");
        }

        _transports = new Dictionary<string, ITransport>(transports, StringComparer.OrdinalIgnoreCase);
        _defaultTransport = _transports.TryGetValue("main", out var main)
            ? main
            : _transports.Values.First();
    }

    public IReadOnlyDictionary<string, ITransport> All => _transports;

    public Task<SentMessage?> SendAsync(
        Email email,
        Envelope? envelope = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(email);

        ITransport selected = _defaultTransport;
        if (email.Headers.TryGetValue("X-Transport", out var transportName) &&
            !string.IsNullOrWhiteSpace(transportName))
        {
            if (!_transports.TryGetValue(transportName.Trim(), out selected!))
            {
                throw new LogicException($"The \"{transportName}\" transport does not exist (available transports: {string.Join(", ", _transports.Keys)}).");
            }
        }

        return selected.SendAsync(email, envelope, cancellationToken);
    }

    public void Reset()
    {
        foreach (var transport in _transports.Values.OfType<IResettable>())
        {
            transport.Reset();
        }
    }
}