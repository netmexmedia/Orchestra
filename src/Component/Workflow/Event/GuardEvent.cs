using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow.Event;

public class GuardEvent<TSubject>(string workflowName, TSubject subject, Transition transition, string currentState)
{
    public string WorkflowName { get; } = workflowName;
    public TSubject Subject { get; } = subject;
    public Transition Transition { get; } = transition;
    public string CurrentState { get; } = currentState;
    public bool IsBlocked { get; set; }
    public string? BlockReason { get; set; }

    public void SetBlocked(string? reason = null)
    {
        IsBlocked = true;
        BlockReason = reason;
    }
}