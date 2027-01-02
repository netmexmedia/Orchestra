namespace Orchestra.Component.Webhook.Matcher;

public sealed class MethodRequestMatcher : IRequestMatcher
{
    private readonly HashSet<string> _allowedMethods;

    public MethodRequestMatcher(params string[] methods)
    {
        if (methods is null || methods.Length == 0)
        {
            throw new ArgumentException("At least one HTTP method must be specified.", nameof(methods));
        }

        _allowedMethods = new HashSet<string>(
            methods.Where(m => !string.IsNullOrWhiteSpace(m)).Select(m => m.Trim().ToUpperInvariant()),
            StringComparer.OrdinalIgnoreCase);

        if (_allowedMethods.Count == 0)
        {
            throw new ArgumentException("At least one non-empty HTTP method must be specified.", nameof(methods));
        }
    }

    public bool Matches(WebhookRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return _allowedMethods.Contains(request.Method);
    }
}