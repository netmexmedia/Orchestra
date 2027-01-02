using System.Collections.ObjectModel;
using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow.Metadata;

public sealed class InMemoryMetadataStore : IMetadataStore
{
    private static readonly IReadOnlyDictionary<string, object?> Empty =
        new ReadOnlyDictionary<string, object?>(new Dictionary<string, object?>(StringComparer.Ordinal));

    private readonly IReadOnlyDictionary<string, object?> _workflowMetadata;
    private readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> _placesMetadata;
    private readonly IReadOnlyDictionary<Transition, IReadOnlyDictionary<string, object?>> _transitionsMetadata;

    public InMemoryMetadataStore(
        IReadOnlyDictionary<string, object?>? workflowMetadata = null,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>>? placesMetadata = null,
        IReadOnlyDictionary<Transition, IReadOnlyDictionary<string, object?>>? transitionsMetadata = null)
    {
        _workflowMetadata = workflowMetadata is null
            ? Empty
            : new ReadOnlyDictionary<string, object?>(new Dictionary<string, object?>(workflowMetadata, StringComparer.Ordinal));

        if (placesMetadata is null || placesMetadata.Count == 0)
        {
            _placesMetadata = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal);
        }
        else
        {
            var places = new Dictionary<string, IReadOnlyDictionary<string, object?>>(placesMetadata.Count, StringComparer.Ordinal);
            foreach (var (place, meta) in placesMetadata)
            {
                places[place] = new ReadOnlyDictionary<string, object?>(
                    new Dictionary<string, object?>(meta, StringComparer.Ordinal));
            }
            _placesMetadata = places;
        }

        if (transitionsMetadata is null || transitionsMetadata.Count == 0)
        {
            _transitionsMetadata = new Dictionary<Transition, IReadOnlyDictionary<string, object?>>();
        }
        else
        {
            var transitions = new Dictionary<Transition, IReadOnlyDictionary<string, object?>>(transitionsMetadata.Count);
            foreach (var (transition, meta) in transitionsMetadata)
            {
                transitions[transition] = new ReadOnlyDictionary<string, object?>(
                    new Dictionary<string, object?>(meta, StringComparer.Ordinal));
            }
            _transitionsMetadata = transitions;
        }
    }

    public IReadOnlyDictionary<string, object?> GetWorkflowMetadata() => _workflowMetadata;

    public IReadOnlyDictionary<string, object?> GetPlaceMetadata(string place)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(place);
        return _placesMetadata.TryGetValue(place, out var meta) ? meta : Empty;
    }

    public IReadOnlyDictionary<string, object?> GetTransitionMetadata(Transition transition)
    {
        ArgumentNullException.ThrowIfNull(transition);
        return _transitionsMetadata.TryGetValue(transition, out var meta) ? meta : Empty;
    }
}
