using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.Broadcast.Jwt;

public sealed class BroadcastTokenValidator(JwtTokenFactory tokenFactory)
{
    private readonly JwtTokenFactory _tokenFactory = tokenFactory ?? throw new ArgumentNullException(nameof(tokenFactory));

    public string? ExtractToken(Request request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var authHeader = request.Headers.Get<string>(HttpHeaders.Authorization);
        if (!string.IsNullOrWhiteSpace(authHeader) &&
            authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var bearer = authHeader["Bearer ".Length..].Trim();
            if (!string.IsNullOrEmpty(bearer))
                return bearer;
        }

        var cookieToken = request.Cookies.Get<string>(BroadcastConstants.AuthorizationCookieName);
        if (!string.IsNullOrWhiteSpace(cookieToken))
        {
            return cookieToken.Trim();
        }

        return null;
    }

    public bool TryValidateRequest(Request request, out BroadcastClaims? claims)
    {
        claims = null;
        var token = ExtractToken(request);
        return token is not null && _tokenFactory.TryValidate(token, out claims);
    }

    public static bool IsTopicAuthorized(IReadOnlyList<string> allowedPatterns, string topic)
    {
        if (allowedPatterns.Count == 0 || string.IsNullOrWhiteSpace(topic))
            return false;

        foreach (var pattern in allowedPatterns)
        {
            if (MatchesTopicPattern(pattern, topic))
                return true;
        }

        return false;
    }

    public static bool MatchesTopicPattern(string pattern, string topic)
    {
        if (string.IsNullOrWhiteSpace(pattern) || string.IsNullOrWhiteSpace(topic))
            return false;

        if (pattern == BroadcastConstants.WildcardTopic)
            return true;

        if (string.Equals(pattern, topic, StringComparison.OrdinalIgnoreCase))
            return true;

        // Support RFC 6570 simple URI template variables like /users/{userId}/books/{bookId}
        var patternSpan = pattern.AsSpan();
        var topicSpan = topic.AsSpan();
        var pIdx = 0;
        var tIdx = 0;

        while (pIdx < patternSpan.Length)
        {
            var openBrace = patternSpan[pIdx..].IndexOf('{');
            if (openBrace < 0)
            {
                var remainingPattern = patternSpan[pIdx..];
                return remainingPattern.IndexOf('}') < 0 &&
                       topicSpan[tIdx..].Equals(remainingPattern, StringComparison.OrdinalIgnoreCase);
            }

            var literalPrefix = patternSpan.Slice(pIdx, openBrace);
            if (literalPrefix.IndexOf('}') >= 0)
                return false;

            if (topicSpan.Length - tIdx < literalPrefix.Length ||
                !topicSpan.Slice(tIdx, literalPrefix.Length).Equals(literalPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            pIdx += openBrace + 1;
            tIdx += literalPrefix.Length;

            var closeBrace = patternSpan[pIdx..].IndexOf('}');
            if (closeBrace <= 0)
                return false;

            var varName = patternSpan.Slice(pIdx, closeBrace);
            if (varName.IndexOf('{') >= 0)
                return false;

            pIdx += closeBrace + 1;

            if (pIdx >= patternSpan.Length)
            {
                var captured = topicSpan[tIdx..];
                return captured.Length > 0 && captured.IndexOf('/') < 0;
            }

            var nextOpen = patternSpan[pIdx..].IndexOf('{');
            var nextLiteral = nextOpen >= 0 ? patternSpan.Slice(pIdx, nextOpen) : patternSpan[pIdx..];
            if (nextLiteral.Length == 0 || nextLiteral.IndexOf('}') >= 0)
                return false;

            var remainingTopic = topicSpan[tIdx..];
            var nextLiteralOffset = remainingTopic.IndexOf(nextLiteral, StringComparison.OrdinalIgnoreCase);
            if (nextLiteralOffset <= 0)
                return false;

            var capturedSegment = remainingTopic[..nextLiteralOffset];
            if (capturedSegment.IndexOf('/') >= 0)
                return false;

            tIdx += nextLiteralOffset;
        }

        return tIdx == topicSpan.Length;
    }
}
