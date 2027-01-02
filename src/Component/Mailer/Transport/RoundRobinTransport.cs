using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer.Transport;

public sealed class RoundRobinTransport(
    IEnumerable<ITransport> transports,
    TimeSpan? retryPeriod = null,
    TimeProvider? timeProvider = null)
    : FailoverTransport(transports, retryPeriod, timeProvider)
{
    private readonly Lock _cursorLock = new();
    private int _cursor = -1;

    protected override int GetInitialTransportIndex(int transportCount)
    {
        lock (_cursorLock)
        {
            _cursor = (_cursor + 1) % transportCount;
            return _cursor;
        }
    }

    protected override void OnTransportSelected(int index)
    {
        // Cursor already advances per SendAsync call for round-robin distribution.
    }

    public override void Reset()
    {
        lock (_cursorLock)
        {
            _cursor = -1;
        }

        base.Reset();
    }
}