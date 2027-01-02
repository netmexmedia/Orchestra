using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow.Event;

public sealed class EnteredEvent<TSubject>(
    string workflowName,
    TSubject subject,
    Marking marking,
    Transition transition,
    string place,
    IMetadataStore metadataStore,
    IDictionary<string, object?>? context = null)
    : WorkflowEvent<TSubject>(workflowName, subject, marking, transition, metadataStore, context)
{
    public string Place { get; } = place;
}