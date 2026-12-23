namespace Orchestra.Component.HttpFoundation;

public class RedirectResponse(string url, int statusCode = 302)
    : Response(string.Empty, statusCode, new Dictionary<string, object?> { ["Location"] = url });
