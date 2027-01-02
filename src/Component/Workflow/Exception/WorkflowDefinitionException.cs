namespace Orchestra.Component.Workflow.Exception;

public class WorkflowDefinitionException : LogicException
{
    public WorkflowDefinitionException(string message)
        : base(message)
    {
    }

    public WorkflowDefinitionException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}