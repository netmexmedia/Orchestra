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
        var parts = candidateMimeType.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
            return false;

        var normalized = parts[0];
        var slashIdx = normalized.IndexOf('/');
        if (slashIdx <= 0)
            return false;

        var candidateType = normalized[..slashIdx];
        var candidateSubType = normalized[(slashIdx + 1)..];

        var typeMatches = Type == "*" || Type.Equals(candidateType, StringComparison.OrdinalIgnoreCase);
        var subTypeMatches = SubType == "*" || SubType.Equals(candidateSubType, StringComparison.OrdinalIgnoreCase);

        if (!typeMatches || !subTypeMatches)
            return false;

        if (Parameters.Count > 0 && parts.Length > 1)
        {
            var candidateParams = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 1; i < parts.Length; i++)
            {
                var eqIdx = parts[i].IndexOf('=');
                if (eqIdx > 0)
                    candidateParams[parts[i][..eqIdx].Trim()] = parts[i][(eqIdx + 1)..].Trim().Trim('"');
            }

            foreach (var (key, val) in Parameters)
            {
                if (candidateParams.TryGetValue(key, out var candVal) &&
                    !candVal.Equals(val, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
        }

        return true;
    }
}
