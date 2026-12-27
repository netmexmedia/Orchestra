using System.Net;

namespace Orchestra.Bundle.WebProfilerBundle.Profiler;

public sealed class WebDebugToolbarRenderer
{
    public string Render(RequestProfile profile)
    {
        var statusColor = profile.StatusCode switch
        {
            >= 500 => "#ef4444",
            >= 400 => "#f59e0b",
            >= 300 => "#3b82f6",
            _ => "#10b981"
        };

        var userLabel = profile.UserIdentifier is not null
            ? $"{WebUtility.HtmlEncode(profile.UserIdentifier)} ({string.Join(", ", profile.UserRoles)})"
            : "anon.";

        var dbSegment = string.Empty;
        if (profile.CollectorData is not null &&
            profile.CollectorData.TryGetValue("db", out var dbData) &&
            dbData.TryGetValue("query_count", out var qCountObj) &&
            qCountObj is int qCount && qCount > 0)
        {
            var qMs = dbData.TryGetValue("total_duration_ms", out var msObj) ? msObj : 0;
            dbSegment = $"<span>DB: <strong style=\"color:#38bdf8;\">{qCount} {(qCount == 1 ? "query" : "queries")} ({qMs} ms)</strong></span>";
        }

        var exSegment = string.Empty;
        if (profile.CollectorData is not null &&
            profile.CollectorData.TryGetValue("exception", out var exData) &&
            exData.TryGetValue("has_exception", out var hasEx) &&
            hasEx is true)
        {
            var exType = exData.TryGetValue("type", out var tObj) ? tObj?.ToString()?.Split('.').LastOrDefault() : "Exception";
            exSegment = $"<span style=\"background:#dc2626;color:#fff;padding:2px 6px;border-radius:4px;font-weight:700;\">! {WebUtility.HtmlEncode(exType)}</span>";
        }

        return $$"""
                 <div id="orchestra-wdt" style="position:fixed;bottom:0;left:0;right:0;z-index:99999;background:#18181b;color:#f4f4f5;font:12px/1.4 ui-monospace,SFMono-Regular,Menlo,monospace;display:flex;align-items:center;gap:18px;padding:7px 16px;border-top:2px solid #6366f1;box-shadow:0 -4px 12px rgba(0,0,0,.35);">
                     <strong style="color:#818cf8;letter-spacing:.5px;">ORCHESTRA</strong>
                     <span><span style="background:{{statusColor}};color:#fff;padding:2px 6px;border-radius:4px;font-weight:700;">{{profile.StatusCode}}</span> {{WebUtility.HtmlEncode(profile.Method)}}</span>
                     <span>Route: <strong style="color:#e4e4e7;">{{WebUtility.HtmlEncode(profile.MatchedRoute)}}</strong></span>
                     <span>Controller: <span style="color:#a1a1aa;">{{WebUtility.HtmlEncode(profile.Controller)}}</span></span>
                     <span>Time: <strong style="color:#34d399;">{{profile.DurationMs:F2}} ms</strong></span>
                     {{dbSegment}}
                     {{exSegment}}
                     <span>User: <strong style="color:#fbbf24;">{{userLabel}}</strong></span>
                     <span style="margin-left:auto;">Token: <a href="/_profiler/{{profile.Token}}" target="_blank" style="color:#818cf8;text-decoration:underline;">{{profile.Token}}</a></span>
                 </div>
                 """;
    }
}
