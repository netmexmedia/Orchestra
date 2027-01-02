using Orchestra.Component.Notifier.Exception;
using Orchestra.Contracts.Notifier;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Notifier.Transport;

public sealed class Transports : ITransport, IResettable
{
    private readonly Dictionary<string, ITransport> _transports;
    private readonly ITransport _defaultTransport;

    public Transports(IDictionary<string, ITransport> transports)
    {
        ArgumentNullException.ThrowIfNull(transports);
        if (transports.Count == 0)
            throw new InvalidArgumentException("Transports collection cannot be empty.");

        _transports = new Dictionary<string, ITransport>(transports, StringComparer.OrdinalIgnoreCase);
        _defaultTransport = _transports.Values.First();
    }

    public string Name => $"transports({string.Join(", ", _transports.Keys)})";

    public IReadOnlyCollection<string> RegisteredNames => _transports.Keys;

    public bool Supports(IMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (!string.IsNullOrWhiteSpace(message.Transport))
        {
            return _transports.TryGetValue(message.Transport, out var named) && named.Supports(message);
        }

        return _defaultTransport.Supports(message);
    }

    public Task<SentMessage?> SendAsync(IMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (!string.IsNullOrWhiteSpace(message.Transport))
        {
            if (!_transports.TryGetValue(message.Transport, out var namedTransport))
                throw new InvalidArgumentException($"The notifier transport \"{message.Transport}\" is not configured.");

            return namedTransport.SendAsync(message, cancellationToken);
        }

        return _defaultTransport.SendAsync(message, cancellationToken);
    }

    public void Reset()
    {
        foreach (var transport in _transports.Values.OfType<IResettable>())
        {
            transport.Reset();
        }
    }
}
