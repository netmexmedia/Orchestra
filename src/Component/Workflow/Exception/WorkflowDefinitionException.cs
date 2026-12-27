namespace Orchestra.Component.Workflow.Exception;

public class WorkflowDefinitionException(string message)
    : InvalidOperationException(message), IWorkflowException;