using Orchestra.Bridge.Fluid;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpFoundation.Session;
using Orchestra.Component.Routing.Exception;
using Orchestra.Component.Security.Authentication;
using Orchestra.Component.Security.Core;
using Orchestra.Contracts.Security;

namespace Orchestra.Bundle.FrameworkBundle.Controller;

public abstract class AbstractController
{
    internal Request? CurrentRequest { get; set; }
    internal SecurityContext? SecurityContext { get; set; }
    internal FluidRenderer? FluidRenderer { get; set; }
    protected ISession Session => CurrentRequest?.Session ?? throw new InvalidOperationException("Session is not available on the current request.");
    protected IUser? GetUser() => SecurityContext?.User;

    protected bool IsGranted(string role) => SecurityContext?.IsGranted(role) ?? false;
    
    protected void AddFlash(string type, string message) => Session.AddFlash(type, message);

    protected void DenyAccessUnlessGranted(string role, string message = "Access Denied.")
    {
        if (SecurityContext?.User is null)
            throw new AuthenticationException("Full authentication is required.");

        if (!IsGranted(role))
            throw new AccessDeniedException(message);
    }

    protected JsonResponse Json(object? data, int statusCode = 200, IDictionary<string, object?>? headers = null)
        => new(data, statusCode, headers);

    protected async Task<Response> RenderAsync(string templatePath, object? model = null, int statusCode = 200)
    {
        if (FluidRenderer is null)
            throw new InvalidOperationException("FluidRenderer is not registered in the container.");

        var html = await FluidRenderer.RenderAsync(templatePath, model);
        return new Response(html, statusCode, new Dictionary<string, object?>
        {
            ["Content-Type"] = "text/html; charset=utf-8"
        });
    }

    protected RedirectResponse Redirect(string url, int statusCode = 302)
        => new(url, statusCode);

    protected ResourceNotFoundException CreateNotFoundException(string message = "Not Found")
        => new(message);
    
    protected void LoginUser(IUser user)
    {
        Session.Set(SessionAuthenticator.SessionUserKey, user);
        if (SecurityContext is not null)
            SecurityContext.User = user;
    }

    protected void Logout()
    {
        Session.Remove(SessionAuthenticator.SessionUserKey);
        if (SecurityContext is not null)
            SecurityContext.User = null;
    }
}