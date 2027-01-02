namespace Orchestra.Component.Webhook.Matcher;

public sealed class HeaderRequestMatcher : IRequestMatcher
{
    public string HeaderName { get; }
    public string? ExpectedValue { get; }
    public StringComparison Comparison { get; }

    public HeaderRequestMatcher(
        string headerName,
        string? expectedValue = null,
        StringComparison comparison = StringComparison.OrdinalIgnoreCase)
    {
        if (string.IsNullOrWhiteSpace(headerName))
        {
            throw new ArgumentException("Header name cannot be null or whitespace.", nameof(headerName));
        }

        HeaderName = headerName.Trim();
        ExpectedValue = expectedValue;
        Comparison = comparison;
    }

    public bool Matches(WebhookRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var actual = request.GetHeader(HeaderName);
        if (string.IsNullOrWhiteSpace(actual))
        {
            return false;
        }

        return ExpectedValue is null || string.Equals(actual.Trim(), ExpectedValue, Comparison);
    }
}