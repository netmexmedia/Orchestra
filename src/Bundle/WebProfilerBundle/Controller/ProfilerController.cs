using Orchestra.Bundle.WebProfilerBundle.Profiler;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Routing.Attribute;
using Orchestra.Component.Routing.Exception;
using Orchestra.Contracts.Service;

namespace Orchestra.Bundle.WebProfilerBundle.Controller;

[AsController]
[Route("/_profiler")]
public sealed class ProfilerController(ProfilerStorage storage, ProfilerPageRenderer? pageRenderer = null)
{
    private readonly ProfilerPageRenderer _pageRenderer = pageRenderer ?? new ProfilerPageRenderer();

    [Route("", methods: ["GET"])]
    public Response Index(Request request)
    {
        var recent = storage.Latest(15).ToList();

        if (WantsJson(request))
            return new JsonResponse(new { recentProfiles = recent });

        var html = _pageRenderer.RenderIndex(recent);
        return new Response(html, HttpStatusCodes.Ok, new Dictionary<string, object?>
        {
            [HttpHeaders.ContentType] = MediaTypes.TextHtmlUtf8
        });
    }

    [Route("/{token}", methods: ["GET"])]
    public Response Show(string token, Request request)
    {
        var profile = storage.Find(token)
                      ?? throw new ResourceNotFoundException($"No profile found for token \"{token}\".");

        if (WantsJson(request))
            return new JsonResponse(profile);

        var panel = request.Query.Get<string>("panel");
        var html = _pageRenderer.RenderDetail(profile, panel);
        return new Response(html, HttpStatusCodes.Ok, new Dictionary<string, object?>
        {
            [HttpHeaders.ContentType] = MediaTypes.TextHtmlUtf8
        });
    }

    private static bool WantsJson(Request request)
        => string.Equals(request.Query.Get<string>("format"), "json", StringComparison.OrdinalIgnoreCase)
           || request.PrefersJson();
}