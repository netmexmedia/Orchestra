using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow.Event;

public class CompletedEvent<TSubject>(
    string workflowName,
    TSubject subject,
    Marking marking,
    Transition transition,
    string fromState,
    IMetadataStore metadataStore,
    IDictionary<string, object?>? context = null)
    : WorkflowEvent<TSubject>(workflowName, subject, marking, transition, metadataStore, context)
{
    public string FromState { get; } = fromState;
    public string ToState => Transition.ToState;
}

public sealed class TransitionCompletedEvent<TSubject>(
    string workflowName,
    TSubject subject,
    Marking marking,
    Transition transition,
    string fromState,
    IMetadataStore metadataStore,
    IDictionary<string, object?>? context = null)
    : CompletedEvent<TSubject>(workflowName, subject, marking, transition, fromState, metadataStore, context);