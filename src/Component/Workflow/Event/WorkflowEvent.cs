using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow.Event;

public abstract class WorkflowEvent(
    string workflowName,
    object subject,
    Marking marking,
    Transition transition,
    IMetadataStore metadataStore,
    IDictionary<string, object?>? context = null)
    : Contracts.EventDispatcher.Event
{
    public string WorkflowName { get; } = workflowName;
    public object SubjectObject { get; } = subject;
    public Marking Marking { get; } = marking;
    public Transition Transition { get; } = transition;
    public IMetadataStore MetadataStore { get; } = metadataStore;
    public IDictionary<string, object?> Context { get; } = context ?? new Dictionary<string, object?>(StringComparer.Ordinal);
}

public abstract class WorkflowEvent<TSubject>(
    string workflowName,
    TSubject subject,
    Marking marking,
    Transition transition,
    IMetadataStore metadataStore,
    IDictionary<string, object?>? context = null)
    : WorkflowEvent(workflowName, subject!, marking, transition, metadataStore, context)
{
    public TSubject Subject { get; } = subject;
}