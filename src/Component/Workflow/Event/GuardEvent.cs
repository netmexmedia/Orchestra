using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow.Event;

public class GuardEvent<TSubject>(
    string workflowName,
    TSubject subject,
    Marking marking,
    Transition transition,
    IMetadataStore metadataStore,
    IDictionary<string, object?>? context = null)
    : WorkflowEvent<TSubject>(workflowName, subject, marking, transition, metadataStore, context)
{
    private readonly TransitionBlockerList _blockers = new();

    public string CurrentState => Marking.Places.Count == 1
        ? Marking.GetSinglePlace()
        : string.Join(", ", Marking.Places.Keys);

    public TransitionBlockerList TransitionBlockerList => _blockers;

    public bool IsBlocked
    {
        get => !_blockers.IsEmpty;
        set
        {
            if (value)
            {
                if (_blockers.IsEmpty)
                    _blockers.Add(TransitionBlocker.CreateUnknown(BlockReason));
            }
            else
            {
                _blockers.Clear();
                BlockReason = null;
            }
        }
    }

    public string? BlockReason { get; set; }

    public void AddTransitionBlocker(TransitionBlocker blocker)
    {
        ArgumentNullException.ThrowIfNull(blocker);
        _blockers.Add(blocker);
        BlockReason ??= blocker.Message;
    }

    public void SetBlocked(string? reason = null)
    {
        BlockReason = reason;
        _blockers.Add(TransitionBlocker.CreateUnknown(reason));
    }
}