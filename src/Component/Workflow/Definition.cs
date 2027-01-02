using Orchestra.Component.Workflow.Exception;
using Orchestra.Component.Workflow.Metadata;
using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow;

public sealed class Definition
{
    private readonly HashSet<string> _placeSet;

    public IReadOnlyList<string> Places { get; }
    public IReadOnlyList<Transition> Transitions { get; }
    public IReadOnlyList<string> InitialPlaces { get; }
    public IMetadataStore MetadataStore { get; }

    public Definition(
        IReadOnlyList<string> places,
        IReadOnlyList<Transition> transitions,
        IReadOnlyList<string>? initialPlaces = null,
        IMetadataStore? metadataStore = null)
    {
        ArgumentNullException.ThrowIfNull(places);
        ArgumentNullException.ThrowIfNull(transitions);

        var orderedPlaces = new List<string>(places.Count);
        var placeSet = new HashSet<string>(StringComparer.Ordinal);
        foreach (var place in places)
        {
            if (string.IsNullOrWhiteSpace(place))
                throw new WorkflowDefinitionException("Workflow places cannot be null or whitespace.");

            if (placeSet.Add(place))
                orderedPlaces.Add(place);
        }

        if (orderedPlaces.Count == 0)
            throw new WorkflowDefinitionException("A workflow definition must contain at least one place.");

        _placeSet = placeSet;
        Places = orderedPlaces;

        var transitionList = new List<Transition>(transitions.Count);
        foreach (var transition in transitions)
        {
            if (transition is null)
                throw new WorkflowDefinitionException("Workflow transitions cannot contain null entries.");

            foreach (var from in transition.Froms)
            {
                if (!placeSet.Contains(from))
                    throw new WorkflowDefinitionException($"Place \"{from}\" referenced in transition \"{transition.Name}\" is not defined in workflow places.");
            }

            foreach (var to in transition.Tos)
            {
                if (!placeSet.Contains(to))
                    throw new WorkflowDefinitionException($"Place \"{to}\" referenced in transition \"{transition.Name}\" is not defined in workflow places.");
            }

            transitionList.Add(transition);
        }
        Transitions = transitionList;

        var resolvedInitial = new List<string>();
        if (initialPlaces is { Count: > 0 })
        {
            foreach (var initial in initialPlaces)
            {
                if (string.IsNullOrWhiteSpace(initial) || !placeSet.Contains(initial))
                    throw new WorkflowDefinitionException($"Initial place \"{initial}\" is not defined in workflow places.");

                if (!resolvedInitial.Contains(initial, StringComparer.Ordinal))
                    resolvedInitial.Add(initial);
            }
        }
        else
        {
            resolvedInitial.Add(orderedPlaces[0]);
        }

        InitialPlaces = resolvedInitial;
        MetadataStore = metadataStore ?? new InMemoryMetadataStore();
    }

    public bool HasPlace(string place)
        => !string.IsNullOrWhiteSpace(place) && _placeSet.Contains(place);
}
