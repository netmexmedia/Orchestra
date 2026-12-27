namespace Orchestra.Contracts.Messenger;

public sealed class Envelope
{
    public object Message { get; }
    public IReadOnlyList<IStamp> Stamps { get; }

    public Envelope(object message, IEnumerable<IStamp>? stamps = null)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (message is Envelope inner)
        {
            Message = inner.Message;
            Stamps = stamps is null
                ? inner.Stamps
                : [.. inner.Stamps, .. stamps];
        }
        else
        {
            Message = message;
            Stamps = stamps?.ToList() ?? [];
        }
    }

    public static Envelope Wrap(object message, params IStamp[] stamps)
        => new(message, stamps);

    public Envelope With(params IStamp[] stamps)
        => new(Message, [.. Stamps, .. stamps]);

    public Envelope WithoutAll<TStamp>() where TStamp : IStamp
        => new(Message, Stamps.Where(s => s is not TStamp));

    public TStamp? Last<TStamp>() where TStamp : class, IStamp
        => Stamps.OfType<TStamp>().LastOrDefault();

    public IReadOnlyList<TStamp> All<TStamp>() where TStamp : class, IStamp
        => Stamps.OfType<TStamp>().ToList();

    public bool Has<TStamp>() where TStamp : class, IStamp
        => Stamps.OfType<TStamp>().Any();
}