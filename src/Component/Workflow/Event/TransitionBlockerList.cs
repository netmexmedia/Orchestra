using System.Collections;

namespace Orchestra.Component.Workflow.Event;

public sealed class TransitionBlockerList : IReadOnlyCollection<TransitionBlocker>
{
    private readonly List<TransitionBlocker> _blockers = [];

    public int Count => _blockers.Count;
    public bool IsEmpty => _blockers.Count == 0;

    public void Add(TransitionBlocker blocker)
    {
        ArgumentNullException.ThrowIfNull(blocker);
        _blockers.Add(blocker);
    }

    public void Clear() => _blockers.Clear();

    public IEnumerator<TransitionBlocker> GetEnumerator() => _blockers.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}