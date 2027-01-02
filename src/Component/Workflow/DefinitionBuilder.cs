using Orchestra.Component.Workflow.Exception;
using Orchestra.Component.Workflow.Metadata;
using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow;

public sealed class DefinitionBuilder
{
    private readonly List<string> _places = [];
    private readonly HashSet<string> _placeSet = new(StringComparer.Ordinal);
    private readonly List<Transition> _transitions = [];
    private readonly List<string> _initialPlaces = [];
    private IMetadataStore? _metadataStore;

    public DefinitionBuilder AddPlace(string place)
    {
        if (string.IsNullOrWhiteSpace(place))
            throw new WorkflowDefinitionException("Place name cannot be null or whitespace.");

        if (_placeSet.Add(place))
            _places.Add(place);

        return this;
    }

    public DefinitionBuilder AddPlaces(params string[] places)
    {
        ArgumentNullException.ThrowIfNull(places);
        foreach (var place in places)
            AddPlace(place);

        return this;
    }

    public DefinitionBuilder SetInitialPlaces(params string[] places)
    {
        ArgumentNullException.ThrowIfNull(places);
        _initialPlaces.Clear();
        foreach (var place in places)
        {
            AddPlace(place);
            if (!_initialPlaces.Contains(place, StringComparer.Ordinal))
                _initialPlaces.Add(place);
        }
        return this;
    }

    public DefinitionBuilder AddTransition(Transition transition)
    {
        ArgumentNullException.ThrowIfNull(transition);
        foreach (var from in transition.Froms)
            AddPlace(from);
        foreach (var to in transition.Tos)
            AddPlace(to);

        _transitions.Add(transition);
        return this;
    }

    public DefinitionBuilder AddTransition(string name, string from, string to)
        => AddTransition(new Transition(name, [from], [to]));

    public DefinitionBuilder AddTransition(string name, IReadOnlyList<string> froms, string to)
        => AddTransition(new Transition(name, froms, [to]));

    public DefinitionBuilder AddTransition(string name, IReadOnlyList<string> froms, IReadOnlyList<string> tos)
        => AddTransition(new Transition(name, froms, tos));

    public DefinitionBuilder SetMetadataStore(IMetadataStore metadataStore)
    {
        _metadataStore = metadataStore ?? throw new ArgumentNullException(nameof(metadataStore));
        return this;
    }

    public Definition Build()
        => new(_places, _transitions, _initialPlaces, _metadataStore);
}
