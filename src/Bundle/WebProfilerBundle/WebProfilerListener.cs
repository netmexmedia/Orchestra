using System.Diagnostics;
using System.Net;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.Security.Authorization;
using Orchestra.Contracts.Security;

namespace Orchestra.Bundle.WebProfilerBundle;

public class WebProfilerListener(ProfilerStorage storage) : IEventSubscriber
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

        // Attach Symfony's signature X-Debug-Token header to every response (including JSON!)
        @event.Response.Headers.Set("X-Debug-Token", token);
        @event.Response.Headers.Set("X-Debug-Token-Link", $"/_profiler/{token}");

        // Inject the HTML toolbar on text/html responses
        var contentType = @event.Response.Headers.Get<string>("Content-Type") ?? string.Empty;
        if (!contentType.Contains("text/html", StringComparison.OrdinalIgnoreCase))
            return;

        var toolbarHtml = RenderToolbar(profile);
        var body = @event.Response.Content;
        var bodyCloseIdx = body.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);

        @event.Response.Content = bodyCloseIdx >= 0
            ? body.Insert(bodyCloseIdx, toolbarHtml)
            : body + toolbarHtml;
    }

    private static string RenderToolbar(RequestProfile p)
    {
        var statusColor = p.StatusCode switch
        {
            >= 500 => "#ef4444",
            >= 400 => "#f59e0b",
            >= 300 => "#3b82f6",
            _ => "#10b981"
        };

        var userLabel = p.UserIdentifier is not null
            ? $"{WebUtility.HtmlEncode(p.UserIdentifier)} ({string.Join(", ", p.UserRoles)})"
            : "anon.";

        return $$"""
            <div id="orchestra-wdt" style="position:fixed;bottom:0;left:0;right:0;z-index:99999;background:#18181b;color:#f4f4f5;font:12px/1.4 ui-monospace,SFMono-Regular,Menlo,monospace;display:flex;align-items:center;gap:18px;padding:7px 16px;border-top:2px solid #6366f1;box-shadow:0 -4px 12px rgba(0,0,0,.35);">
                <strong style="color:#818cf8;letter-spacing:.5px;">ORCHESTRA</strong>
                <span><span style="background:{{statusColor}};color:#fff;padding:2px 6px;border-radius:4px;font-weight:700;">{{p.StatusCode}}</span> {{WebUtility.HtmlEncode(p.Method)}}</span>
                <span>Route: <strong style="color:#e4e4e7;">{{WebUtility.HtmlEncode(p.MatchedRoute)}}</strong></span>
                <span>Controller: <span style="color:#a1a1aa;">{{WebUtility.HtmlEncode(p.Controller)}}</span></span>
                <span>Time: <strong style="color:#34d399;">{{p.DurationMs:F2}} ms</strong></span>
                <span>User: <strong style="color:#fbbf24;">{{userLabel}}</strong></span>
                <span style="margin-left:auto;">Token: <a href="/_profiler/{{p.Token}}" target="_blank" style="color:#818cf8;text-decoration:underline;">{{p.Token}}</a></span>
            </div>
            """;
    }
}
