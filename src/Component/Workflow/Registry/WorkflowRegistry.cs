using Orchestra.Component.Workflow.Exception;
using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow.Registry;

public sealed class WorkflowRegistry : IWorkflowRegistry
{
    private readonly Lock _lock = new();
    private readonly List<(IWorkflow Workflow, IWorkflowSupportStrategy Strategy)> _entries = [];

    public void AddWorkflow(IWorkflow workflow, IWorkflowSupportStrategy? supportStrategy = null)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        var strategy = supportStrategy ?? new InstanceOfSupportStrategy(workflow.SubjectType);

        lock (_lock)
        {
            _entries.RemoveAll(e => string.Equals(e.Workflow.Name, workflow.Name, StringComparison.Ordinal));
            _entries.Add((workflow, strategy));
        }
    }

    public bool Has(object subject, string? workflowName = null)
    {
        ArgumentNullException.ThrowIfNull(subject);
        return FindMatches(subject, workflowName).Count > 0;
    }

    public IWorkflow Get(object subject, string? workflowName = null)
    {
        ArgumentNullException.ThrowIfNull(subject);
        var matches = FindMatches(subject, workflowName);

        if (matches.Count == 0)
        {
            var detail = workflowName is null
                ? $"Unable to find a workflow for class \"{subject.GetType().FullName}\"."
                : $"Unable to find workflow \"{workflowName}\" for class \"{subject.GetType().FullName}\".";
            throw new InvalidArgumentException(detail);
        }

        if (matches.Count > 1)
        {
            var names = string.Join(", ", matches.Select(w => w.Name));
            throw new InvalidArgumentException(
                $"Too many workflows ({names}) match class \"{subject.GetType().FullName}\"; please specify a workflow name.");
        }

        return matches[0];
    }

    public IWorkflow<TSubject> Get<TSubject>(TSubject subject, string? workflowName = null) where TSubject : notnull
    {
        var workflow = Get((object)subject, workflowName);
        if (workflow is IWorkflow<TSubject> typed)
            return typed;

        throw new InvalidArgumentException(
            $"Workflow \"{workflow.Name}\" does not implement {nameof(IWorkflow<TSubject>)} for \"{typeof(TSubject).Name}\".");
    }

    public IReadOnlyList<IWorkflow> All(object subject)
    {
        ArgumentNullException.ThrowIfNull(subject);
        return FindMatches(subject, workflowName: null);
    }

    private List<IWorkflow> FindMatches(object subject, string? workflowName)
    {
        List<(IWorkflow Workflow, IWorkflowSupportStrategy Strategy)> snapshot;
        lock (_lock)
            snapshot = [.. _entries];

        var matches = new List<IWorkflow>();
        foreach (var (workflow, strategy) in snapshot)
        {
            if (workflowName is not null && !string.Equals(workflow.Name, workflowName, StringComparison.Ordinal))
                continue;

            if (strategy.Supports(workflow, subject))
                matches.Add(workflow);
        }

        return matches;
    }
}
