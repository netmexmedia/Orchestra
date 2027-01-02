using System.Runtime.CompilerServices;
using Orchestra.Component.Messenger.Transport;
using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Scheduler.Messenger;

public sealed class SchedulerTransport(
    string scheduleName,
    Func<CancellationToken, ValueTask<IReadOnlyList<Envelope>>> pollAsync) : IReceiver
{
    private readonly Func<CancellationToken, ValueTask<IReadOnlyList<Envelope>>> _pollAsync =
        pollAsync ?? throw new ArgumentNullException(nameof(pollAsync));

    public string ScheduleName { get; } = scheduleName;

    public async IAsyncEnumerable<Envelope> GetAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var envelopes = await _pollAsync(cancellationToken);
        foreach (var envelope in envelopes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return envelope;
        }
    }

    public Task AckAsync(Envelope envelope, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task RejectAsync(Envelope envelope, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}