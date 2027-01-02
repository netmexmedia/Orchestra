
namespace Orchestra.Contracts.Workflow.Exception;

public class TransitionNotAllowedException(
    string workflowName,
    string transitionName,
    string currentState,
    string? reason = null)
    : System.Exception(reason ?? $"Transition \"{transitionName}\" is not allowed on workflow \"{workflowName}\" from state \"{currentState}\"."),
        IWorkflowException
{
    public string WorkflowName { get; } = workflowName;
    public string TransitionName { get; } = transitionName;
    public string CurrentState { get; } = currentState;
}