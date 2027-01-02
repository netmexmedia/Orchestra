using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow.MarkingStore;

public sealed class DelegateMarkingStore<TSubject>(
    Func<TSubject, string> getState,
    Action<TSubject, string> setState) : IMarkingStore<TSubject>
{
    private readonly Func<TSubject, string> _getState = getState ?? throw new ArgumentNullException(nameof(getState));
    private readonly Action<TSubject, string> _setState = setState ?? throw new ArgumentNullException(nameof(setState));

    public Marking GetMarking(TSubject subject)
    {
        ArgumentNullException.ThrowIfNull(subject);
        var state = _getState(subject);
        var marking = new Marking();
        if (!string.IsNullOrWhiteSpace(state))
            marking.Mark(state);
        return marking;
    }

    public void SetMarking(TSubject subject, Marking marking, IReadOnlyDictionary<string, object?>? context = null)
    {
        ArgumentNullException.ThrowIfNull(subject);
        ArgumentNullException.ThrowIfNull(marking);

        marking.Context = context;
        _setState(subject, marking.GetSinglePlace());
    }
}