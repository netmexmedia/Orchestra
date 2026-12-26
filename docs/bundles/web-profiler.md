# WebProfilerBundle Guide
**WebProfilerBundle** records detailed execution profiles for every HTTP request, attaches `X-Debug-Token` headers to all responses, injects a Symfony-style web debug toolbar into HTML responses, and exposes `/_profiler` endpoints for inspecting recent requests.
## Table of Contents

- [Configuration](#configuration)
- [Inspecting Request Profiles (`/_profiler`)](#inspecting-request-profiles-_profiler)
- [Response Debug Headers](#response-debug-headers)

---

## Configuration
Enable `WebProfilerBundle` (typically in `dev` environments) in `config/bundles.yaml`:
```yaml
bundles:
  Orchestra.Bundle.FrameworkBundle.FrameworkBundle: [all]
  Orchestra.Bundle.WebProfilerBundle.WebProfilerBundle: [dev]
```
Configure the toolbar and history retention in `config/packages/web_profiler.yaml`:
```yaml
web_profiler:
  toolbar: true
  max_profiles: 50
```

## Inspecting Request Profiles (`/_profiler`)
* `GET /_profiler` : Returns the 15 most recent `RequestProfile` entries (method, path, matched route, controller, status code, duration in ms, user identifier, and roles).
* `GET /_profiler/{token}` : Returns the full `RequestProfile` for an 8-character debug token (or `404` if evicted/unknown).

## Response Debug Headers
Every non-profiler HTTP response automatically includes:
* `X-Debug-Token` : The 8-character token uniquely identifying the captured `RequestProfile`.
* `X-Debug-Token-Link` : Relative link (`/_profiler/{token}`) to inspect the profile directly.