namespace Orchestra.Component.Workflow.Exception;

public class UndefinedTransitionException(string workflowName, string transitionName)
    : LogicException($"Transition \"{transitionName}\" is not defined for workflow \"{workflowName}\".")
{
    public string WorkflowName { get; } = workflowName;
    public string TransitionName { get; } = transitionName;
}