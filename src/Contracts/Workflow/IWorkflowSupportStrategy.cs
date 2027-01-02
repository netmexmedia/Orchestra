namespace Orchestra.Contracts.Workflow;

public interface IWorkflowSupportStrategy
{
    bool Supports(IWorkflow workflow, object subject);
}