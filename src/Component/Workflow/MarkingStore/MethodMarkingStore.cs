using System.Reflection;
using Orchestra.Component.Workflow.Exception;
using Orchestra.Contracts.Workflow;

namespace Orchestra.Component.Workflow.MarkingStore;

public sealed class MethodMarkingStore<TSubject> : IMarkingStore<TSubject>
{
    private readonly PropertyInfo _property;
    private readonly bool _singleState;

    public MethodMarkingStore(bool singleState = true, string propertyName = "Marking")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);
        _singleState = singleState;

        var prop = typeof(TSubject).GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        if (prop is null || !prop.CanRead || !prop.CanWrite)
        {
            throw new LogicException(
                $"Subject type \"{typeof(TSubject).Name}\" must expose a public readable and writable property \"{propertyName}\".");
        }

        _property = prop;
    }

    public Marking GetMarking(TSubject subject)
    {
        ArgumentNullException.ThrowIfNull(subject);
        var value = _property.GetValue(subject);

        if (value is null)
            return new Marking();

        if (_singleState)
        {
            if (value is not string place)
                throw new LogicException($"Property \"{_property.Name}\" on \"{typeof(TSubject).Name}\" must be of type string when singleState is true.");

            var marking = new Marking();
            if (!string.IsNullOrWhiteSpace(place))
                marking.Mark(place);
            return marking;
        }

        return value switch
        {
            IDictionary<string, int> dict => new Marking(new Dictionary<string, int>(dict, StringComparer.Ordinal)),
            IReadOnlyDictionary<string, int> roDict => new Marking(roDict),
            IEnumerable<string> places => new Marking(places),
            _ => throw new LogicException(
                $"Property \"{_property.Name}\" on \"{typeof(TSubject).Name}\" must be IDictionary<string, int> or ICollection<string> when singleState is false.")
        };
    }

    public void SetMarking(TSubject subject, Marking marking, IReadOnlyDictionary<string, object?>? context = null)
    {
        ArgumentNullException.ThrowIfNull(subject);
        ArgumentNullException.ThrowIfNull(marking);

        marking.Context = context;

        if (_singleState)
        {
            _property.SetValue(subject, marking.GetSinglePlace());
            return;
        }

        var propType = _property.PropertyType;
        if (propType.IsAssignableFrom(typeof(Dictionary<string, int>)))
        {
            _property.SetValue(subject, new Dictionary<string, int>(marking.Places, StringComparer.Ordinal));
            return;
        }

        if (propType.IsAssignableFrom(typeof(List<string>)))
        {
            _property.SetValue(subject, marking.Places.Keys.ToList());
            return;
        }

        if (propType.IsAssignableFrom(typeof(HashSet<string>)))
        {
            _property.SetValue(subject, new HashSet<string>(marking.Places.Keys, StringComparer.Ordinal));
            return;
        }

        throw new LogicException(
            $"Cannot assign multi-state marking to property \"{_property.Name}\" of type \"{propType.Name}\".");
    }
}
