using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow.Event;

public sealed class TransitionEvent<TSubject>(
    string workflowName,
    TSubject subject,
    Marking marking,
    Transition transition,
    IMetadataStore metadataStore,
    IDictionary<string, object?>? context = null)
    : WorkflowEvent<TSubject>(workflowName, subject, marking, transition, metadataStore, context);