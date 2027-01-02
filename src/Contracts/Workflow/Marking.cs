namespace Orchestra.Contracts.Workflow;

public sealed class Marking
{
    private readonly Dictionary<string, int> _places = new(StringComparer.Ordinal);
    private Dictionary<string, object?>? _context;

    public Marking()
    {
    }

    public Marking(IEnumerable<string> places)
    {
        ArgumentNullException.ThrowIfNull(places);
        foreach (var place in places)
            Mark(place);
    }

    public Marking(IReadOnlyDictionary<string, int> representation)
    {
        ArgumentNullException.ThrowIfNull(representation);
        foreach (var (place, count) in representation)
        {
            if (count > 0)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(place);
                _places[place] = count;
            }
        }
    }

    public IReadOnlyDictionary<string, int> Places => _places;

    public bool IsSinglePlace => _places.Count == 1;

    public IReadOnlyDictionary<string, object?>? Context
    {
        get => _context;
        set => _context = value is null ? null : new Dictionary<string, object?>(value, StringComparer.Ordinal);
    }

    public void Mark(string place, int count = 1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(place);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        _places[place] = _places.TryGetValue(place, out var current) ? current + count : count;
    }

    public void Unmark(string place, int count = 1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(place);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        if (!_places.TryGetValue(place, out var current))
            return;

        if (current <= count)
            _places.Remove(place);
        else
            _places[place] = current - count;
    }

    public bool Has(string place)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(place);
        return _places.TryGetValue(place, out var count) && count > 0;
    }

    public int GetTokenCount(string place)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(place);
        return _places.TryGetValue(place, out var count) ? count : 0;
    }

    public string GetSinglePlace()
    {
        if (_places.Count != 1)
            throw new InvalidOperationException($"Expected marking to have exactly 1 active place, but found {_places.Count}.");

        foreach (var key in _places.Keys)
            return key;

        throw new InvalidOperationException("Marking is empty.");
    }

    public Marking Clone()
    {
        var copy = new Marking(_places);
        if (_context is not null)
            copy._context = new Dictionary<string, object?>(_context, StringComparer.Ordinal);
        return copy;
    }
}
