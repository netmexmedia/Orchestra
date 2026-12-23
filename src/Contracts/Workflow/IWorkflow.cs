namespace Orchestra.Contracts.Workflow;

public interface IWorkflow<TSubject>
{
    string Name { get; }
    string GetMarking(TSubject subject);
    bool Can(TSubject subject, string transitionName);
    Task ApplyAsync(TSubject subject, string transitionName, CancellationToken cancellationToken = default);
    IReadOnlyList<Transition> GetEnabledTransitions(TSubject subject);
}