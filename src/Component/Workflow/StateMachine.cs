using Orchestra.Component.Workflow.Event;
using Orchestra.Component.Workflow.Exception;
using Orchestra.Contracts.EventDispatcher;
using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow;

public class StateMachine<TSubject>(
    string name,
    Func<TSubject, string> getState,
    Action<TSubject, string> setState,
    IEventDispatcher? dispatcher = null) : IWorkflow<TSubject>
{
    private readonly List<Transition> _transitions = [];

    public string Name { get; } = name;
    public IReadOnlyList<Transition> Transitions => _transitions;

    public StateMachine<TSubject> AddTransition(string transitionName, string from, string to)
        => AddTransition(transitionName, [from], to);

    public StateMachine<TSubject> AddTransition(string transitionName, IReadOnlyList<string> fromStates, string to)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(transitionName);
        ArgumentException.ThrowIfNullOrWhiteSpace(to);

        if (fromStates is null || fromStates.Count == 0)
            throw new WorkflowDefinitionException($"Transition \"{transitionName}\" in workflow \"{Name}\" must define at least one source state.");

        _transitions.Add(new Transition(transitionName, fromStates, to));
        return this;
    }

    public string GetMarking(TSubject subject) => getState(subject);

    public bool Can(TSubject subject, string transitionName)
        => FindValidTransition(subject, transitionName, out _) is not null;

    public IReadOnlyList<Transition> GetEnabledTransitions(TSubject subject)
    {
        var current = GetMarking(subject);
        return _transitions
            .Where(t => t.FromStates.Contains(current, StringComparer.Ordinal) && Can(subject, t.Name))
            .ToList();
    }

    public async Task ApplyAsync(TSubject subject, string transitionName, CancellationToken cancellationToken = default)
    {
        var current = GetMarking(subject);
        var (transition, blockReason) = await FindValidTransitionAsync(subject, transitionName, cancellationToken);

        if (transition is null)
            throw new TransitionNotAllowedException(Name, transitionName, current, blockReason);

        setState(subject, transition.ToState);

        if (dispatcher is not null)
        {
            await dispatcher.DispatchAsync(
                new TransitionCompletedEvent<TSubject>(Name, subject, transition, current),
                cancellationToken);
        }
    }

    private Transition? FindValidTransition(TSubject subject, string transitionName, out string? blockReason)
    {
        blockReason = null;
        var current = GetMarking(subject);

        var candidate = _transitions.FirstOrDefault(t =>
            t.Name.Equals(transitionName, StringComparison.Ordinal) &&
            t.FromStates.Contains(current, StringComparer.Ordinal));

        if (candidate is null)
            return null;

        if (dispatcher is not null)
        {
            var guard = new GuardEvent<TSubject>(Name, subject, candidate, current);
            dispatcher.DispatchAsync(guard).GetAwaiter().GetResult();
            if (guard.IsBlocked)
            {
                blockReason = guard.BlockReason;
                return null;
            }
        }

        return candidate;
    }

    private async Task<(Transition? Transition, string? BlockReason)> FindValidTransitionAsync(
        TSubject subject,
        string transitionName,
        CancellationToken cancellationToken)
    {
        var current = GetMarking(subject);

        var candidate = _transitions.FirstOrDefault(t =>
            t.Name.Equals(transitionName, StringComparison.Ordinal) &&
            t.FromStates.Contains(current, StringComparer.Ordinal));

        if (candidate is null)
            return (null, null);

        if (dispatcher is not null)
        {
            var guard = new GuardEvent<TSubject>(Name, subject, candidate, current);
            await dispatcher.DispatchAsync(guard, cancellationToken);
            if (guard.IsBlocked)
                return (null, guard.BlockReason);
        }

        return (candidate, null);
    }
}
