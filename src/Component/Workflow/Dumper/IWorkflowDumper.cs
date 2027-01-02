using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow.Dumper;

public interface IWorkflowDumper
{
    string Dump(Definition definition, Marking? marking = null, string? workflowName = null);
}