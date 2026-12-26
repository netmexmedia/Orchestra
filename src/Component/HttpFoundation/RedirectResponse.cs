using Orchestra.Component.HttpFoundation.Exception;

namespace Orchestra.Component.HttpFoundation;

public class RedirectResponse : Response
{
    public string TargetUrl { get; }

    public RedirectResponse(string url, int statusCode = HttpStatusCodes.Found)
        : base(string.Empty, statusCode, new Dictionary<string, object?> { [HttpHeaders.Location] = ValidateUrl(url) })
    {
        TargetUrl = url;
    }

    private static string ValidateUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new InvalidRedirectException("Cannot redirect to an empty URL.");

        return url;
    }
}