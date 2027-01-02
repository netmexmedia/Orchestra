using Orchestra.Component.Workflow.Exception;
using Orchestra.Component.Workflow.MarkingStore;
using Orchestra.Component.Workflow.Validator;
using Orchestra.Contracts.EventDispatcher;
using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow;

public sealed class StateMachine<TSubject> : Workflow<TSubject>
{
    private readonly Lock _mutationLock = new();
    private readonly List<string> _places = [];
    private readonly List<Transition> _transitions = [];

    public IReadOnlyList<Transition> Transitions => Definition.Transitions;

    public StateMachine(
        string name,
        Definition definition,
        IMarkingStore<TSubject>? markingStore = null,
        IEventDispatcher? dispatcher = null)
        : base(
            name,
            NormalizeStateMachineDefinition(definition),
            markingStore ?? new MethodMarkingStore<TSubject>(singleState: true),
            dispatcher,
            new StateMachineValidator())
    {
        var normalized = Definition;
        _places.AddRange(normalized.Places);
        _transitions.AddRange(normalized.Transitions);
    }

    public StateMachine(
        string name,
        Func<TSubject, string> getState,
        Action<TSubject, string> setState,
        IEventDispatcher? dispatcher = null)
        : base(
            name,
            new Definition(["__initial__"], []),
            new DelegateMarkingStore<TSubject>(getState, setState),
            dispatcher,
            new StateMachineValidator())
    {
    }

    public StateMachine<TSubject> AddTransition(string transitionName, string from, string to)
        => AddTransition(transitionName, [from], to);

    public StateMachine<TSubject> AddTransition(string transitionName, IReadOnlyList<string> fromStates, string to)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(transitionName);
        ArgumentException.ThrowIfNullOrWhiteSpace(to);

        if (fromStates is null || fromStates.Count == 0)
            throw new WorkflowDefinitionException($"Transition \"{transitionName}\" in workflow \"{Name}\" must define at least one source state.");

        for (var i = 0; i < fromStates.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(fromStates[i]))
                throw new WorkflowDefinitionException($"Transition \"{transitionName}\" in workflow \"{Name}\" contains a null or whitespace source state.");
        }

        lock (_mutationLock)
        {
            foreach (var from in fromStates)
            {
                if (!_places.Contains(from, StringComparer.Ordinal))
                    _places.Add(from);

                if (!_places.Contains(to, StringComparer.Ordinal))
                    _places.Add(to);

                _transitions.Add(new Transition(transitionName, [from], [to]));
            }

            var updated = new Definition([.. _places], [.. _transitions], [_places[0]], MetadataStore);
            UpdateDefinition(updated, new StateMachineValidator());
        }

        return this;
    }

    private static Definition NormalizeStateMachineDefinition(Definition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var expanded = new List<Transition>(definition.Transitions.Count);
        foreach (var transition in definition.Transitions)
        {
            if (transition.Froms.Count <= 1)
            {
                expanded.Add(transition);
            }
            else
            {
                foreach (var from in transition.Froms)
                    expanded.Add(new Transition(transition.Name, [from], transition.Tos));
            }
        }

        return new Definition(definition.Places, expanded, definition.InitialPlaces, definition.MetadataStore);
    }
}
