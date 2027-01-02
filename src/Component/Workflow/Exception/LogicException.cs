namespace Orchestra.Component.Workflow.Exception;

public class LogicException : WorkflowException
{
    public LogicException(string message)
        : base(message)
    {
    }

    public LogicException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}