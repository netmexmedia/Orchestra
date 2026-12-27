namespace Orchestra.Component.HttpFoundation;

public sealed record AcceptHeaderItem(
    string MediaType,
    double Quality,
    IReadOnlyDictionary<string, string> Parameters)
{
    public string Type { get; } = MediaType.Contains('/')
        ? MediaType[..MediaType.IndexOf('/')]
        : MediaType;

    public string SubType { get; } = MediaType.Contains('/')
        ? MediaType[(MediaType.IndexOf('/') + 1)..]
        : "*";

    public int Specificity => (Type == "*" ? 0 : 2) + (SubType == "*" ? 0 : 1) + Parameters.Count;

    public bool Matches(string candidateMimeType)
    {
        var normalized = candidateMimeType.Split(';', 2)[0].Trim();
        var slashIdx = normalized.IndexOf('/');
        if (slashIdx <= 0)
            return false;

        var candidateType = normalized[..slashIdx];
        var candidateSubType = normalized[(slashIdx + 1)..];

        var typeMatches = Type == "*" || Type.Equals(candidateType, StringComparison.OrdinalIgnoreCase);
        var subTypeMatches = SubType == "*" || SubType.Equals(candidateSubType, StringComparison.OrdinalIgnoreCase);

        return typeMatches && subTypeMatches;
    }
}