using Orchestra.Contracts.Workflow.Exception;

namespace Orchestra.Component.Workflow.Exception;

public class WorkflowException : System.Exception, IWorkflowException
{
    public WorkflowException(string message)
        : base(message)
    {
    }

    public WorkflowException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}