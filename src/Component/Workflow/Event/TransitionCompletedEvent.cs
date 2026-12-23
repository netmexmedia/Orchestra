using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow.Event;

public class TransitionCompletedEvent<TSubject>(string workflowName, TSubject subject, Transition transition, string fromState)
{
    public string WorkflowName { get; } = workflowName;
    public TSubject Subject { get; } = subject;
    public Transition Transition { get; } = transition;
    public string FromState { get; } = fromState;
    public string ToState => Transition.ToState;
}