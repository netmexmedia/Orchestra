namespace Orchestra.Component.Workflow.Validator;

public interface IWorkflowValidator
{
    void Validate(Definition definition, string workflowName);
}