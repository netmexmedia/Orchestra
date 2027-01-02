namespace Orchestra.Contracts.Workflow;

public sealed record Transition
{
    public string Name { get; }
    public IReadOnlyList<string> Froms { get; }
    public IReadOnlyList<string> Tos { get; }

    public IReadOnlyList<string> FromStates => Froms;

    public string ToState => Tos[0];

    public Transition(string name, IReadOnlyList<string> froms, IReadOnlyList<string> tos)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(froms);
        ArgumentNullException.ThrowIfNull(tos);

        if (froms.Count == 0)
            throw new ArgumentException($"Transition \"{name}\" must define at least one source place.", nameof(froms));
        if (tos.Count == 0)
            throw new ArgumentException($"Transition \"{name}\" must define at least one target place.", nameof(tos));

        var normalizedFroms = new string[froms.Count];
        for (var i = 0; i < froms.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(froms[i]))
                throw new ArgumentException($"Transition \"{name}\" contains a null or empty source place at index {i}.", nameof(froms));
            normalizedFroms[i] = froms[i];
        }

        var normalizedTos = new string[tos.Count];
        for (var i = 0; i < tos.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(tos[i]))
                throw new ArgumentException($"Transition \"{name}\" contains a null or empty target place at index {i}.", nameof(tos));
            normalizedTos[i] = tos[i];
        }

        Name = name;
        Froms = normalizedFroms;
        Tos = normalizedTos;
    }

    public Transition(string name, IReadOnlyList<string> fromStates, string toState)
        : this(name, fromStates, [toState])
    {
    }

    public bool Equals(Transition? other)
    {
        if (other is null)
            return false;
        if (ReferenceEquals(this, other))
            return true;

        return string.Equals(Name, other.Name, StringComparison.Ordinal)
            && Froms.SequenceEqual(other.Froms, StringComparer.Ordinal)
            && Tos.SequenceEqual(other.Tos, StringComparer.Ordinal);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Name, StringComparer.Ordinal);
        foreach (var from in Froms)
            hash.Add(from, StringComparer.Ordinal);
        foreach (var to in Tos)
            hash.Add(to, StringComparer.Ordinal);
        return hash.ToHashCode();
    }
}
