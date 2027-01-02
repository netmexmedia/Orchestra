using System.Text.RegularExpressions;
using Orchestra.Component.HttpClient.Exception;
using Orchestra.Contracts.HttpClient;

namespace Orchestra.Component.HttpClient;

public sealed class ScopingHttpClient : IHttpClient
{
    private readonly IHttpClient _inner;
    private readonly IReadOnlyList<(Regex Pattern, HttpClientOptions Options)> _scopes;
    private readonly HttpClientOptions _defaultOptions;

    public ScopingHttpClient(
        IHttpClient inner,
        IEnumerable<KeyValuePair<string, HttpClientOptions>> optionsByRegexp,
        string? defaultRegexp = null)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        ArgumentNullException.ThrowIfNull(optionsByRegexp);

        var list = new List<(Regex, HttpClientOptions)>();
        HttpClientOptions? resolvedDefault = null;

        foreach (var (pattern, opts) in optionsByRegexp)
        {
            if (string.IsNullOrEmpty(pattern))
            {
                throw new InvalidArgumentException("Scope regex pattern cannot be empty.");
            }

            Regex compiled;
            try
            {
                compiled = new Regex(pattern, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(500));
            }
            catch (ArgumentException ex)
            {
                throw new InvalidArgumentException($"Invalid scope regex pattern \"{pattern}\": {ex.Message}", nameof(optionsByRegexp), ex);
            }

            list.Add((compiled, opts));
            if (defaultRegexp is not null && string.Equals(pattern, defaultRegexp, StringComparison.Ordinal))
            {
                resolvedDefault = opts;
            }
        }

        _scopes = list;
        _defaultOptions = resolvedDefault ?? new HttpClientOptions();
    }

    private ScopingHttpClient(
        IHttpClient inner,
        IReadOnlyList<(Regex Pattern, HttpClientOptions Options)> scopes,
        HttpClientOptions defaultOptions)
    {
        _inner = inner;
        _scopes = scopes;
        _defaultOptions = defaultOptions;
    }

    public static ScopingHttpClient ForBaseUri(
        IHttpClient inner,
        string baseUri,
        HttpClientOptions? defaultOptions = null)
    {
        if (string.IsNullOrWhiteSpace(baseUri))
        {
            throw new InvalidArgumentException("BaseUri cannot be empty.", nameof(baseUri));
        }

        var merged = (defaultOptions ?? new HttpClientOptions()) with { BaseUri = baseUri };
        var escaped = "^" + Regex.Escape(baseUri.TrimEnd('/')) + "(?:/|$|\\?)";
        return new ScopingHttpClient(
            inner,
            new[] { KeyValuePair.Create(escaped, merged) },
            escaped);
    }

    public Task<IResponse> RequestAsync(
        string method,
        string url,
        HttpClientOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var baseMerged = _defaultOptions.MergeWith(options);
        var resolvedUri = HttpClientOptionsResolver.ResolveUri(url, baseMerged);
        var resolvedUrlString = resolvedUri.ToString();

        HttpClientOptions? matchedScope = null;
        for (var i = 0; i < _scopes.Count; i++)
        {
            if (_scopes[i].Pattern.IsMatch(resolvedUrlString))
            {
                matchedScope = _scopes[i].Options;
                break;
            }
        }

        var finalOptions = matchedScope is not null
            ? matchedScope.MergeWith(options)
            : baseMerged;

        return _inner.RequestAsync(method, resolvedUrlString, finalOptions, cancellationToken);
    }

    public IResponseStream Stream(IEnumerable<IResponse> responses, TimeSpan? timeout = null)
        => _inner.Stream(responses, timeout);

    public IHttpClient WithOptions(HttpClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new ScopingHttpClient(_inner, _scopes, _defaultOptions.MergeWith(options));
    }
}
