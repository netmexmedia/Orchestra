namespace Orchestra.Contracts.Workflow;

public interface IWorkflow
{
    string Name { get; }
    Type SubjectType { get; }
    IMetadataStore MetadataStore { get; }
}

public interface IWorkflow<in TSubject> : IWorkflow
{
    string GetMarking(TSubject subject);
    Marking GetPetriMarking(TSubject subject);

    bool Can(TSubject subject, string transitionName);
    Task<bool> CanAsync(TSubject subject, string transitionName, CancellationToken cancellationToken = default);

    Task ApplyAsync(TSubject subject, string transitionName, CancellationToken cancellationToken = default);
    Task<Marking> ApplyAsync(
        TSubject subject,
        string transitionName,
        IReadOnlyDictionary<string, object?>? context,
        CancellationToken cancellationToken = default);

    IReadOnlyList<Transition> GetEnabledTransitions(TSubject subject);
    Task<IReadOnlyList<Transition>> GetEnabledTransitionsAsync(TSubject subject, CancellationToken cancellationToken = default);

    Transition? GetEnabledTransition(TSubject subject, string transitionName);
}