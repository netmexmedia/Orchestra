namespace Orchestra.Contracts.Workflow;

public interface IWorkflowRegistry
{
    void AddWorkflow(IWorkflow workflow, IWorkflowSupportStrategy? supportStrategy = null);
    bool Has(object subject, string? workflowName = null);
    IWorkflow Get(object subject, string? workflowName = null);
    IWorkflow<TSubject> Get<TSubject>(TSubject subject, string? workflowName = null) where TSubject : notnull;
    IReadOnlyList<IWorkflow> All(object subject);
}