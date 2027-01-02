using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace Orchestra.Component.EventDispatcher.Event;

public class GenericEvent : Orchestra.Contracts.EventDispatcher.Event, IDictionary<string, object?>
{
    private readonly Dictionary<string, object?> _arguments;

    public object? Subject { get; }

    public GenericEvent(object? subject = null, IDictionary<string, object?>? arguments = null)
    {
        Subject = subject;
        _arguments = arguments is null
            ? new Dictionary<string, object?>()
            : new Dictionary<string, object?>(arguments);
    }

    public object? GetArgument(string key)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (!_arguments.TryGetValue(key, out var value))
            throw new ArgumentException($"Argument \"{key}\" not found.", nameof(key));

        return value;
    }

    public GenericEvent SetArgument(string key, object? value)
    {
        ArgumentNullException.ThrowIfNull(key);
        _arguments[key] = value;
        return this;
    }

    public bool HasArgument(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _arguments.ContainsKey(key);
    }

    public object? this[string key]
    {
        get => GetArgument(key);
        set => SetArgument(key, value);
    }

    public ICollection<string> Keys => _arguments.Keys;
    public ICollection<object?> Values => _arguments.Values;
    public int Count => _arguments.Count;
    public bool IsReadOnly => false;

    public void Add(string key, object? value) => _arguments.Add(key, value);
    public bool ContainsKey(string key) => _arguments.ContainsKey(key);
    public bool Remove(string key) => _arguments.Remove(key);
    public bool TryGetValue(string key, [MaybeNullWhen(false)] out object? value) => _arguments.TryGetValue(key, out value);
    public void Add(KeyValuePair<string, object?> item) => ((ICollection<KeyValuePair<string, object?>>)_arguments).Add(item);
    public void Clear() => _arguments.Clear();
    public bool Contains(KeyValuePair<string, object?> item) => ((ICollection<KeyValuePair<string, object?>>)_arguments).Contains(item);
    public void CopyTo(KeyValuePair<string, object?>[] array, int arrayIndex) => ((ICollection<KeyValuePair<string, object?>>)_arguments).CopyTo(array, arrayIndex);
    public bool Remove(KeyValuePair<string, object?> item) => ((ICollection<KeyValuePair<string, object?>>)_arguments).Remove(item);
    public IEnumerator<KeyValuePair<string, object?>> GetEnumerator() => _arguments.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// Strongly-typed <see cref="GenericEvent"/> carrying a typed subject.
/// </summary>
public class GenericEvent<TSubject> : GenericEvent
{
    public new TSubject Subject { get; }

    public GenericEvent(TSubject subject, IDictionary<string, object?>? arguments = null)
        : base(subject, arguments)
    {
        Subject = subject;
    }
}
