using System.Diagnostics;
using Orchestra.Bundle.WebProfilerBundle.Collector;
using Orchestra.Bundle.WebProfilerBundle.Profiler;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.Security.Authorization;
using Orchestra.Contracts.Security;

namespace Orchestra.Bundle.WebProfilerBundle.EventListener;

public sealed class WebProfilerListener(
    ProfilerStorage storage,
    WebDebugToolbarRenderer renderer,
    bool toolbarEnabled = true,
    IEnumerable<IDataCollector>? collectors = null) : IEventSubscriber
{
    private const string StopwatchKey = "_profiler.stopwatch";
    private const string ControllerKey = "_profiler.controller";
    private const string TokenKey = "_profiler.token";
    private const string DurationKey = "_profiler.duration_ms";
    private const string ExceptionKey = "_profiler.exception";

    private readonly IReadOnlyList<IDataCollector> _collectors = collectors?.ToList() ?? [];

    public IEnumerable<EventSubscription> GetSubscribedEvents()
    {
        yield return EventSubscription.For<RequestEvent>(OnKernelRequest, priority: 512);
        yield return EventSubscription.For<ControllerEvent>(OnKernelController, priority: 0);
        yield return EventSubscription.For<ViewEvent>(OnKernelView, priority: 0);
        yield return EventSubscription.For<ExceptionEvent>(OnKernelException, priority: 0);
        yield return EventSubscription.For<ResponseEvent>(OnKernelResponse, priority: -256);
    }

    private void OnKernelRequest(RequestEvent @event)
    {
        if (!@event.IsMainRequest || @event.Request.PathInfo.StartsWith("/_profiler", StringComparison.OrdinalIgnoreCase))
            return;

        foreach (var collector in _collectors)
            collector.Reset();

        RecordKernelEvent(nameof(RequestEvent), 512);

        var token = Guid.NewGuid().ToString("N")[..8];
        @event.Request.Attributes.Set(TokenKey, token);
        @event.Request.Attributes.Set(StopwatchKey, Stopwatch.StartNew());
    }

    private void OnKernelController(ControllerEvent @event)
    {
        if (!@event.IsMainRequest)
            return;

        RecordKernelEvent(nameof(ControllerEvent), 0);

        var name = $"{@event.ControllerInstance.GetType().Name}::{@event.ControllerMethod.Name}";
        @event.Request.Attributes.Set(ControllerKey, name);
    }

    private void OnKernelView(ViewEvent @event)
    {
        if (@event.IsMainRequest)
            RecordKernelEvent(nameof(ViewEvent), 0);
    }

    private void OnKernelException(ExceptionEvent @event)
    {
        if (!@event.IsMainRequest)
            return;

        RecordKernelEvent(nameof(ExceptionEvent), 0);
        @event.Request.Attributes.Set(ExceptionKey, @event.Throwable);
    }

    private void OnKernelResponse(ResponseEvent @event)
    {
        if (!@event.IsMainRequest || @event.Request.PathInfo.StartsWith("/_profiler", StringComparison.OrdinalIgnoreCase))
            return;

        RecordKernelEvent(nameof(ResponseEvent), -256);

        var sw = @event.Request.Attributes.Get<Stopwatch>(StopwatchKey);
        sw?.Stop();

        var token = @event.Request.Attributes.Get<string>(TokenKey) ?? Guid.NewGuid().ToString("N")[..8];
        var route = @event.Request.Attributes.Get<string>("_route") ?? "(none)";
        var controller = @event.Request.Attributes.Get<string>(ControllerKey) ?? "(none)";
        var user = @event.Request.Attributes.Get<IUser>(FirewallListener.UserAttributeKey);
        var durationMs = Math.Round(sw?.Elapsed.TotalMilliseconds ?? 0, 2);
        var capturedEx = @event.Request.Attributes.Get<System.Exception>(ExceptionKey);

        @event.Request.Attributes.Set(DurationKey, durationMs);

        Dictionary<string, IReadOnlyDictionary<string, object?>>? collectorSnapshots = null;
        if (_collectors.Count > 0)
        {
            collectorSnapshots = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.OrdinalIgnoreCase);
            foreach (var collector in _collectors)
            {
                collector.Collect(@event.Request, @event.Response, capturedEx);
                collectorSnapshots[collector.Name] = collector.GetData();
            }
        }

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
            UserRoles: user?.Roles ?? [],
            CollectorData: collectorSnapshots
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

    private void RecordKernelEvent(string eventName, int priority)
    {
        foreach (var collector in _collectors.OfType<EventCollector>())
        {
            collector.RecordEvent(eventName, priority);
        }
    }
}
