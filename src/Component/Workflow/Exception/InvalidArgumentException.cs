namespace Orchestra.Component.Workflow.Exception;

public class InvalidArgumentException : WorkflowException
{
    public InvalidArgumentException(string message)
        : base(message)
    {
    }

    public InvalidArgumentException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}