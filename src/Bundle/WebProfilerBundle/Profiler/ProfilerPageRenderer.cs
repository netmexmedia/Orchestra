using System.Net;
using System.Text;
using System.Text.Json;

namespace Orchestra.Bundle.WebProfilerBundle.Profiler;

public sealed class ProfilerPageRenderer
{
    private static readonly JsonSerializerOptions PrettyJson = new() { WriteIndented = true };

    public string RenderIndex(IEnumerable<RequestProfile> recentProfiles)
    {
        var rows = new StringBuilder();
        foreach (var p in recentProfiles)
        {
            var badgeColor = StatusBadgeColor(p.StatusCode);
            var queryCount = GetCollectorInt(p, "db", "query_count");
            rows.AppendLine($$"""
                <tr>
                    <td><a href="/_profiler/{{WebUtility.HtmlEncode(p.Token)}}" style="color:#818cf8;font-weight:600;">{{WebUtility.HtmlEncode(p.Token)}}</a></td>
                    <td><span style="background:{{badgeColor}};color:#fff;padding:2px 7px;border-radius:4px;font-weight:700;">{{p.StatusCode}}</span></td>
                    <td><strong>{{WebUtility.HtmlEncode(p.Method)}}</strong></td>
                    <td>{{WebUtility.HtmlEncode(p.PathInfo)}}</td>
                    <td>{{WebUtility.HtmlEncode(p.MatchedRoute)}}</td>
                    <td>{{p.DurationMs:F2}} ms</td>
                    <td>{{queryCount}}</td>
                    <td>{{WebUtility.HtmlEncode(p.UserIdentifier ?? "anon.")}}</td>
                    <td>{{p.TimestampUtc:yyyy-MM-dd HH:mm:ss}} UTC</td>
                </tr>
                """);
        }

        return $$"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
                <meta charset="utf-8" />
                <title>Orchestra Web Profiler</title>
                <style>
                    body { margin:0; font-family: ui-sans-serif, system-ui, -apple-system, sans-serif; background:#09090b; color:#e4e4e7; }
                    header { background:#18181b; border-bottom:1px solid #27272a; padding:16px 24px; display:flex; align-items:center; gap:12px; }
                    header h1 { margin:0; font-size:18px; color:#818cf8; }
                    main { padding:24px; max-width:1280px; margin:0 auto; }
                    table { width:100%; border-collapse:collapse; background:#18181b; border-radius:8px; overflow:hidden; }
                    th, td { text-align:left; padding:10px 14px; border-bottom:1px solid #27272a; font-size:13px; }
                    th { background:#27272a; color:#a1a1aa; text-transform:uppercase; font-size:11px; letter-spacing:.05em; }
                    tr:hover td { background:#1f1f23; }
                </style>
            </head>
            <body>
                <header>
                    <h1>ORCHESTRA PROFILER</h1>
                    <span style="color:#a1a1aa;font-size:13px;">Recent HTTP Requests</span>
                </header>
                <main>
                    <table>
                        <thead>
                            <tr>
                                <th>Token</th>
                                <th>Status</th>
                                <th>Method</th>
                                <th>Path</th>
                                <th>Route</th>
                                <th>Time</th>
                                <th>DB Queries</th>
                                <th>User</th>
                                <th>Timestamp</th>
                            </tr>
                        </thead>
                        <tbody>
                            {{rows}}
                        </tbody>
                    </table>
                </main>
            </body>
            </html>
            """;
    }

    public string RenderDetail(RequestProfile profile, string? activePanel = null)
    {
        var panels = new[]
        {
            ("request", "Request / Response"),
            ("security", "Security"),
            ("db", $"Database ({GetCollectorInt(profile, "db", "query_count")})"),
            ("event", $"Events ({GetCollectorInt(profile, "event", "event_count")})"),
            ("messenger", $"Messenger ({GetCollectorInt(profile, "messenger", "message_count")})"),
            ("exception", "Exception")
        };

        var selected = string.IsNullOrWhiteSpace(activePanel) ? "request" : activePanel.ToLowerInvariant();
        var navHtml = new StringBuilder();
        foreach (var (key, label) in panels)
        {
            var isActive = key == selected;
            var bg = isActive ? "#312e81" : "transparent";
            var color = isActive ? "#e0e7ff" : "#a1a1aa";
            navHtml.AppendLine(
                $"<a href=\"/_profiler/{WebUtility.HtmlEncode(profile.Token)}?panel={key}\" style=\"display:block;padding:10px 14px;border-radius:6px;margin-bottom:4px;text-decoration:none;background:{bg};color:{color};font-weight:600;font-size:13px;\">{WebUtility.HtmlEncode(label)}</a>");
        }

        var panelContent = RenderPanelContent(profile, selected);
        var statusColor = StatusBadgeColor(profile.StatusCode);

        return $$"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
                <meta charset="utf-8" />
                <title>Profiler {{WebUtility.HtmlEncode(profile.Token)}} - Orchestra</title>
                <style>
                    body { margin:0; font-family: ui-sans-serif, system-ui, -apple-system, sans-serif; background:#09090b; color:#e4e4e7; }
                    header { background:#18181b; border-bottom:1px solid #27272a; padding:14px 24px; display:flex; align-items:center; gap:16px; }
                    .layout { display:grid; grid-template-columns:230px 1fr; min-height:calc(100vh - 56px); }
                    aside { background:#121215; border-right:1px solid #27272a; padding:16px; }
                    main { padding:24px; overflow-x:auto; }
                    .card { background:#18181b; border:1px solid #27272a; border-radius:8px; padding:16px; margin-bottom:16px; }
                    pre { background:#09090b; border:1px solid #27272a; padding:12px; border-radius:6px; overflow-x:auto; font-size:12px; color:#d4d4d8; }
                    table { width:100%; border-collapse:collapse; font-size:13px; }
                    th, td { text-align:left; padding:8px 10px; border-bottom:1px solid #27272a; }
                    th { color:#a1a1aa; width:220px; }
                </style>
            </head>
            <body>
                <header>
                    <a href="/_profiler" style="color:#818cf8;text-decoration:none;font-weight:700;">&larr; ORCHESTRA PROFILER</a>
                    <span style="background:{{statusColor}};color:#fff;padding:2px 8px;border-radius:4px;font-weight:700;">{{profile.StatusCode}}</span>
                    <strong>{{WebUtility.HtmlEncode(profile.Method)}} {{WebUtility.HtmlEncode(profile.PathInfo)}}</strong>
                    <span style="color:#a1a1aa;margin-left:auto;">Token: <code>{{WebUtility.HtmlEncode(profile.Token)}}</code> &bull; {{profile.DurationMs:F2}} ms</span>
                </header>
                <div class="layout">
                    <aside>
                        {{navHtml}}
                    </aside>
                    <main>
                        {{panelContent}}
                    </main>
                </div>
            </body>
            </html>
            """;
    }

    private static string RenderPanelContent(RequestProfile profile, string panelKey)
    {
        if (profile.CollectorData is null || !profile.CollectorData.TryGetValue(panelKey, out var data))
        {
            return $$"""
                <div class="card">
                    <h2 style="margin-top:0;">{{WebUtility.HtmlEncode(panelKey.ToUpperInvariant())}}</h2>
                    <p style="color:#a1a1aa;">No collector data recorded for panel "{{WebUtility.HtmlEncode(panelKey)}}".</p>
                </div>
                """;
        }

        var rows = new StringBuilder();
        foreach (var (key, value) in data)
        {
            var renderedVal = value is string s
                ? $"<code>{WebUtility.HtmlEncode(s)}</code>"
                : $"<pre>{WebUtility.HtmlEncode(JsonSerializer.Serialize(value, PrettyJson))}</pre>";

            rows.AppendLine($"<tr><th>{WebUtility.HtmlEncode(key)}</th><td>{renderedVal}</td></tr>");
        }

        return $$"""
            <div class="card">
                <h2 style="margin-top:0;color:#818cf8;">{{WebUtility.HtmlEncode(panelKey.ToUpperInvariant())}} Collector</h2>
                <table>
                    <tbody>
                        {{rows}}
                    </tbody>
                </table>
            </div>
            """;
    }

    private static int GetCollectorInt(RequestProfile profile, string collector, string key)
    {
        if (profile.CollectorData is not null &&
            profile.CollectorData.TryGetValue(collector, out var section) &&
            section.TryGetValue(key, out var val) &&
            val is int count)
        {
            return count;
        }

        return 0;
    }

    private static string StatusBadgeColor(int statusCode) => statusCode switch
    {
        >= 500 => "#ef4444",
        >= 400 => "#f59e0b",
        >= 300 => "#3b82f6",
        _ => "#10b981"
    };
}
