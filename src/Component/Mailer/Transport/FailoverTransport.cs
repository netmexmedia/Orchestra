using System.Text;
using Orchestra.Component.Mailer.Exception;
using Orchestra.Contracts.Mailer;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Mailer.Transport;

public class FailoverTransport : ITransport, IResettable
{
    private readonly Lock _lock = new();
    private readonly List<ITransport> _transports;
    private readonly TimeSpan _retryPeriod;
    private readonly TimeProvider _timeProvider;
    private readonly Dictionary<ITransport, DateTimeOffset> _deadTransports = [];
    private int _currentIndex;

    public FailoverTransport(
        IEnumerable<ITransport> transports,
        TimeSpan? retryPeriod = null,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(transports);
        _transports = [.. transports];
        if (_transports.Count == 0)
        {
            throw new LogicException("FailoverTransport requires at least one transport.");
        }

        _retryPeriod = retryPeriod ?? TimeSpan.FromSeconds(60);
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    protected virtual int GetInitialTransportIndex(int transportCount)
    {
        lock (_lock)
        {
            return _currentIndex % transportCount;
        }
    }

    protected virtual void OnTransportSelected(int index)
    {
        lock (_lock)
        {
            _currentIndex = index;
        }
    }

    public async Task<SentMessage?> SendAsync(
        Email email,
        Envelope? envelope = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(email);

        var count = _transports.Count;
        var startIndex = GetInitialTransportIndex(count);
        var debugLog = new StringBuilder();
        var exceptions = new List<System.Exception>();

        for (var attempt = 0; attempt < count; attempt++)
        {
            var index = (startIndex + attempt) % count;
            var transport = _transports[index];

            if (!IsTransportAlive(transport))
            {
                continue;
            }

            try
            {
                var sent = await transport.SendAsync(email, envelope, cancellationToken).ConfigureAwait(false);
                OnTransportSelected(index);
                if (sent is not null && debugLog.Length > 0)
                {
                    sent.AppendDebug(debugLog.ToString());
                }

                return sent;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (LogicException)
            {
                throw;
            }
            catch (System.Exception ex)
            {
                MarkTransportDead(transport);
                exceptions.Add(ex);
                debugLog.AppendLine($"[failover] Transport {transport} failed: {ex.Message}");
            }
        }

        // All transports were marked dead or failed during this cycle — probe all of them once
        if (exceptions.Count == 0)
        {
            for (var attempt = 0; attempt < count; attempt++)
            {
                var index = (startIndex + attempt) % count;
                var transport = _transports[index];

                try
                {
                    var sent = await transport.SendAsync(email, envelope, cancellationToken).ConfigureAwait(false);
                    MarkTransportAlive(transport);
                    OnTransportSelected(index);
                    return sent;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (LogicException)
                {
                    throw;
                }
                catch (System.Exception ex)
                {
                    MarkTransportDead(transport);
                    exceptions.Add(ex);
                    debugLog.AppendLine($"[failover] Transport {transport} failed: {ex.Message}");
                }
            }
        }

        var inner = exceptions.Count == 1 ? exceptions[0] : new AggregateException(exceptions);
        throw new TransportException("All transports failed.", inner, debugLog.ToString());
    }

    public virtual void Reset()
    {
        lock (_lock)
        {
            _deadTransports.Clear();
            _currentIndex = 0;
        }

        foreach (var transport in _transports.OfType<IResettable>())
        {
            transport.Reset();
        }
    }

    private bool IsTransportAlive(ITransport transport)
    {
        lock (_lock)
        {
            if (!_deadTransports.TryGetValue(transport, out var failedAt))
            {
                return true;
            }

            if (_timeProvider.GetUtcNow() - failedAt >= _retryPeriod)
            {
                _deadTransports.Remove(transport);
                return true;
            }

            return false;
        }
    }

    private void MarkTransportDead(ITransport transport)
    {
        lock (_lock)
        {
            _deadTransports[transport] = _timeProvider.GetUtcNow();
        }
    }

    private void MarkTransportAlive(ITransport transport)
    {
        lock (_lock)
        {
            _deadTransports.Remove(transport);
        }
    }
}
