using Orchestra.Contracts.Workflow.Exception;

namespace Orchestra.Component.Workflow.Exception;

public class NotEnabledTransitionException(
    string workflowName,
    string transitionName,
    string currentState,
    string? reason = null)
    : TransitionNotAllowedException(workflowName, transitionName, currentState, reason);