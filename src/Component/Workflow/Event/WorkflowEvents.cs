namespace Orchestra.Component.Workflow.Event;

public static class WorkflowEvents
{
    public const string Guard = "workflow.guard";
    public const string Leave = "workflow.leave";
    public const string Transition = "workflow.transition";
    public const string Enter = "workflow.enter";
    public const string Entered = "workflow.entered";
    public const string Completed = "workflow.completed";
    public const string Announce = "workflow.announce";

    public static string ForWorkflow(string stage, string workflowName)
        => $"workflow.{workflowName}.{stage}";

    public static string ForSubject(string stage, string workflowName, string targetName)
        => $"workflow.{workflowName}.{stage}.{targetName}";
}