using Orchestra.Bridge.Fluid;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpFoundation.Session;
using Orchestra.Component.HttpKernel;
using Orchestra.Component.Routing.Loader;
using Orchestra.Component.Security.Authentication;
using Orchestra.Component.Security.Core;
using Orchestra.Contracts.HttpKernel;
using Orchestra.Contracts.Routing.Exception;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Bundle.FrameworkBundle.Controller;

public abstract class AbstractController
{
    internal Request? CurrentRequest { get; set; }
    internal SecurityContext? SecurityContext { get; set; }
    internal FluidRenderer? FluidRenderer { get; set; }
    internal IHttpKernel? HttpKernel { get; set; }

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

    protected BinaryFileResponse File(
        string filePath,
        string? fileName = null,
        ContentDisposition disposition = ContentDisposition.Attachment,
        int statusCode = HttpStatusCodes.Ok)
        => new(filePath, statusCode, contentDisposition: disposition, fileName: fileName);

    protected StreamedResponse Stream(
        Func<Stream, CancellationToken, Task> callback,
        int statusCode = HttpStatusCodes.Ok,
        IDictionary<string, object?>? headers = null)
        => new(callback, statusCode, headers);

    protected StreamedResponse Stream(
        Action<Stream> callback,
        int statusCode = HttpStatusCodes.Ok,
        IDictionary<string, object?>? headers = null)
        => new(callback, statusCode, headers);

    protected async Task<Response> ForwardAsync(
        Type controllerType,
        string actionName,
        IDictionary<string, object?>? attributes = null,
        IDictionary<string, object?>? query = null,
        CancellationToken cancellationToken = default)
    {
        if (HttpKernel is null)
            throw new InvalidOperationException("IHttpKernel is not available on the current controller.");

        var method = controllerType.GetMethod(actionName)
            ?? throw new InvalidOperationException($"Action \"{actionName}\" was not found on controller \"{controllerType.FullName}\".");

        var subRequest = Request.Create(
            CurrentRequest?.PathInfo ?? "/_fragment",
            HttpMethods.Get,
            query: query);

        subRequest.Attributes.Set(HttpKernelAttributes.Controller, new ControllerReference(controllerType, method));
        if (attributes is not null)
        {
            foreach (var (key, value) in attributes)
                subRequest.Attributes.Set(key, value);
        }

        return await HttpKernel.HandleAsync(subRequest, HttpRequestType.SubRequest, cancellationToken: cancellationToken);
    }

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
