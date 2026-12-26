using System.Diagnostics;
using Orchestra.Bundle.WebProfilerBundle.Profiler;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.Security.Authorization;
using Orchestra.Contracts.Security;

namespace Orchestra.Bundle.WebProfilerBundle.EventListener;

public sealed class WebProfilerListener(
    ProfilerStorage storage,
    WebDebugToolbarRenderer renderer,
    bool toolbarEnabled = true) : IEventSubscriber
{
    private const string StopwatchKey = "_profiler.stopwatch";
    private const string ControllerKey = "_profiler.controller";
    private const string TokenKey = "_profiler.token";

    public IEnumerable<EventSubscription> GetSubscribedEvents()
    {
        yield return EventSubscription.For<RequestEvent>(OnKernelRequest, priority: 512);
        yield return EventSubscription.For<ControllerEvent>(OnKernelController, priority: 0);
        yield return EventSubscription.For<ResponseEvent>(OnKernelResponse, priority: -256);
    }

    private void OnKernelRequest(RequestEvent @event)
    {
        var token = Guid.NewGuid().ToString("N")[..8];
        @event.Request.Attributes.Set(TokenKey, token);
        @event.Request.Attributes.Set(StopwatchKey, Stopwatch.StartNew());
    }

    private void OnKernelController(ControllerEvent @event)
    {
        var name = $"{@event.ControllerInstance.GetType().Name}::{@event.ControllerMethod.Name}";
        @event.Request.Attributes.Set(ControllerKey, name);
    }

    private void OnKernelResponse(ResponseEvent @event)
    {
        if (@event.Request.PathInfo.StartsWith("/_profiler", StringComparison.OrdinalIgnoreCase))
            return;

        var sw = @event.Request.Attributes.Get<Stopwatch>(StopwatchKey);
        sw?.Stop();

        var token = @event.Request.Attributes.Get<string>(TokenKey) ?? Guid.NewGuid().ToString("N")[..8];
        var route = @event.Request.Attributes.Get<string>("_route") ?? "(none)";
        var controller = @event.Request.Attributes.Get<string>(ControllerKey) ?? "(none)";
        var user = @event.Request.Attributes.Get<IUser>(FirewallListener.UserAttributeKey);
        var durationMs = Math.Round(sw?.Elapsed.TotalMilliseconds ?? 0, 2);

        var profile = new RequestProfile(
            Token: token,
            TimestampUtc: DateTime.UtcNow,
            Method: @event.Request.Method,
            PathInfo: @event.Request.PathInfo,
            MatchedRoute: route,
            Controller: controller,
            StatusCode: @event.Response.StatusCode,
            DurationMs: durationMs,
            UserIdentifier: user?.UserIdentifier,
            UserRoles: user?.Roles ?? []
        );

        storage.Save(profile);

        @event.Response.Headers.Set("X-Debug-Token", token);
        @event.Response.Headers.Set("X-Debug-Token-Link", $"/_profiler/{token}");

        if (!toolbarEnabled)
            return;

        var contentType = @event.Response.Headers.Get<string>("Content-Type") ?? string.Empty;
        if (!contentType.Contains("text/html", StringComparison.OrdinalIgnoreCase))
            return;

        var toolbarHtml = renderer.Render(profile);
        var body = @event.Response.Content;
        var bodyCloseIdx = body.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);

        @event.Response.Content = bodyCloseIdx >= 0
            ? body.Insert(bodyCloseIdx, toolbarHtml)
            : body + toolbarHtml;
    }
}
