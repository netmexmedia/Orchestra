using System.Globalization;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Event;

namespace Orchestra.Component.HttpKernel.EventListener;

public class CorsListener(CorsOptions? options = null) : IEventSubscriber
{
    private readonly CorsOptions _options = options ?? new CorsOptions();

    public IEnumerable<EventSubscription> GetSubscribedEvents()
    {
        yield return EventSubscription.For<RequestEvent>(OnKernelRequest, priority: 250);
        yield return EventSubscription.For<ResponseEvent>(OnKernelResponse, priority: 0);
    }

    private void OnKernelRequest(RequestEvent @event)
    {
        if (!@event.IsMainRequest || !MatchesPath(@event.Request))
            return;

        var origin = @event.Request.Headers.Get<string>(HttpHeaders.Origin);
        if (string.IsNullOrWhiteSpace(origin))
            return;

        if (!@event.Request.IsMethod(HttpMethods.Options) ||
            !@event.Request.Headers.Has(HttpHeaders.AccessControlRequestMethod))
        {
            return;
        }

        if (!IsOriginAllowed(origin))
        {
            @event.SetResponse(new Response(string.Empty, HttpStatusCodes.Forbidden));
            return;
        }

        var requestedMethod = @event.Request.Headers.Get<string>(HttpHeaders.AccessControlRequestMethod);
        if (string.IsNullOrWhiteSpace(requestedMethod) || !IsMethodAllowed(requestedMethod))
        {
            @event.SetResponse(new Response(string.Empty, HttpStatusCodes.MethodNotAllowed));
            return;
        }

        var response = new Response(string.Empty, HttpStatusCodes.NoContent);
        ApplyOriginHeaders(response, origin);

        response.Headers.Set(
            HttpHeaders.AccessControlAllowMethods,
            string.Join(", ", _options.AllowedMethods.Select(m => m.ToUpperInvariant())));

        var requestedHeaders = @event.Request.Headers.Get<string>(HttpHeaders.AccessControlRequestHeaders);
        if (_options.AllowedHeaders.Contains("*"))
        {
            if (!string.IsNullOrWhiteSpace(requestedHeaders))
                response.Headers.Set(HttpHeaders.AccessControlAllowHeaders, requestedHeaders);
        }
        else if (_options.AllowedHeaders.Count > 0)
        {
            response.Headers.Set(HttpHeaders.AccessControlAllowHeaders, string.Join(", ", _options.AllowedHeaders));
        }

        if (_options.MaxAge > 0)
        {
            response.Headers.Set(HttpHeaders.AccessControlMaxAge, _options.MaxAge.ToString(CultureInfo.InvariantCulture));
        }

        @event.SetResponse(response);
    }

    private void OnKernelResponse(ResponseEvent @event)
    {
        if (!@event.IsMainRequest || !MatchesPath(@event.Request))
            return;

        var origin = @event.Request.Headers.Get<string>(HttpHeaders.Origin);
        if (string.IsNullOrWhiteSpace(origin) || !IsOriginAllowed(origin))
            return;

        ApplyOriginHeaders(@event.Response, origin);

        if (_options.ExposedHeaders.Count > 0)
        {
            @event.Response.Headers.Set(HttpHeaders.AccessControlExposeHeaders, string.Join(", ", _options.ExposedHeaders));
        }
    }

    private bool MatchesPath(Request request)
        => string.IsNullOrWhiteSpace(_options.PathPrefix) ||
           request.PathInfo.StartsWith(_options.PathPrefix, StringComparison.OrdinalIgnoreCase);

    private bool IsOriginAllowed(string origin)
    {
        foreach (var allowed in _options.AllowedOrigins)
        {
            if (allowed == "*")
                return true;

            if (string.Equals(allowed, origin, StringComparison.OrdinalIgnoreCase))
                return true;

            var firstWildcard = allowed.IndexOf('*');
            if (firstWildcard >= 0 && allowed.IndexOf('*', firstWildcard + 1) < 0)
            {
                var prefix = allowed[..firstWildcard];
                var suffix = allowed[(firstWildcard + 1)..];
                if (origin.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                    origin.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) &&
                    origin.Length >= prefix.Length + suffix.Length)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool IsMethodAllowed(string method)
        => _options.AllowedMethods.Contains("*") ||
           _options.AllowedMethods.Any(m => string.Equals(m, method, StringComparison.OrdinalIgnoreCase));

    private void ApplyOriginHeaders(Response response, string origin)
    {
        var allowWildcard = _options.AllowedOrigins.Contains("*") && !_options.AllowCredentials;
        response.Headers.Set(HttpHeaders.AccessControlAllowOrigin, allowWildcard ? "*" : origin);

        var existingVary = response.Headers.Get<string>(HttpHeaders.Vary);
        if (string.IsNullOrWhiteSpace(existingVary))
        {
            response.Headers.Set(HttpHeaders.Vary, HttpHeaders.Origin);
        }
        else if (!existingVary.Split(',', StringSplitOptions.TrimEntries)
                     .Contains(HttpHeaders.Origin, StringComparer.OrdinalIgnoreCase))
        {
            response.Headers.Set(HttpHeaders.Vary, $"{existingVary}, {HttpHeaders.Origin}");
        }

        if (_options.AllowCredentials)
        {
            response.Headers.Set(HttpHeaders.AccessControlAllowCredentials, "true");
        }
    }
}
