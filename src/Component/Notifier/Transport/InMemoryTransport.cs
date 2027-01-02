using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Transport;

public sealed class InMemoryTransport : AbstractTransport
{
    private readonly Lock _lock = new();
    private readonly List<IMessage> _messages = [];

    public override string Name => "inmemory://default";

    public IReadOnlyList<IMessage> Messages
    {
        get
        {
            lock (_lock)
            {
                return [.. _messages];
            }
        }
    }

    public override bool Supports(IMessage message) => true;

    protected override Task<SentMessage?> DoSendAsync(IMessage message, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _messages.Add(message);
        }

        return Task.FromResult<SentMessage?>(new SentMessage(message, Name, Guid.NewGuid().ToString("N")));
    }

    public override void Reset()
    {
        lock (_lock)
        {
            _messages.Clear();
        }
    }
}