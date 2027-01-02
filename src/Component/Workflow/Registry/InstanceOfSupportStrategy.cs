using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow.Registry;

public sealed class InstanceOfSupportStrategy(Type? supportedType = null) : IWorkflowSupportStrategy
{
    public Type? SupportedType { get; } = supportedType;

    public bool Supports(IWorkflow workflow, object subject)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        ArgumentNullException.ThrowIfNull(subject);

        var targetType = SupportedType ?? workflow.SubjectType;
        return targetType.IsInstanceOfType(subject);
    }
}