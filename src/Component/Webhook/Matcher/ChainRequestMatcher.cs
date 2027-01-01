namespace Orchestra.Component.Webhook.Matcher;

public sealed class ChainRequestMatcher(IEnumerable<IRequestMatcher> matchers) : IRequestMatcher
{
    private readonly IRequestMatcher[] _matchers = matchers?.ToArray()
                                                   ?? throw new ArgumentNullException(nameof(matchers));

    public ChainRequestMatcher(params IRequestMatcher[] matchers)
        : this((IEnumerable<IRequestMatcher>)matchers)
    {
    }

    public bool Matches(WebhookRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        foreach (var matcher in _matchers)
        {
            if (!matcher.Matches(request))
            {
                return false;
            }
        }

        return true;
    }
}