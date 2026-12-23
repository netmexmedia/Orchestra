namespace Orchestra.Contracts.Workflow;

public class TransitionNotAllowedException(string workflowName, string transitionName, string currentState, string? reason = null)
    : Exception(reason ?? $"Transition \"{transitionName}\" is not allowed on workflow \"{workflowName}\" from state \"{currentState}\".")
{
    public string WorkflowName { get; } = workflowName;
    public string TransitionName { get; } = transitionName;
    public string CurrentState { get; } = currentState;
}