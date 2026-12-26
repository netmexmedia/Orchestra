# HTTP Request Lifecycle

`KestrelApplicationExtensions.UseOrchestra(...)` bridges every incoming Kestrel `HttpContext` into `HttpFoundation.Request`, passes it through `HttpKernel.HandleAsync(...)`, and writes the resulting `HttpFoundation.Response` back to Kestrel.

## Event Pipeline

`HttpKernel` dispatches events through `IEventDispatcher` in priority order:

1. **`RequestEvent` (kernel.request)**
    * `SessionListener` initializes session state from cookies.
    * `WebProfilerListener` starts request timing and generates `X-Debug-Token`.
    * `LocaleListener` resolves `_locale` from query parameters or session.
    * `RouterListener` matches the URL via `UrlMatcher` and populates `_route` and `_controller`.
    * `FirewallListener` runs matching `IAuthenticator` implementations and enforces `access_control` rules.
    * `RateLimitListener` enforces rate-limit policies.
2. **Controller & Argument Resolution**
    * `ArgumentResolver` resolves action parameters using prioritized `IArgumentValueResolver` implementations (`RequestValueResolver`, `RequestAttributeValueResolver`, `RequestPayloadValueResolver`, `UploadedFileValueResolver`, `CurrentUserValueResolver`, `EntityValueResolver`, `ServiceValueResolver`).
3. **`ControllerEvent` (kernel.controller)**
    * `ControllerContextListener` injects `CurrentRequest`, `SecurityContext`, and `FluidRenderer` onto `AbstractController` instances.
4. **Action Execution & `ViewEvent` (kernel.view)**
    * If the controller returns a non-`Response` object (such as a DTO or anonymous view model), `JsonViewListener` serializes it via `ISerializer` (respecting `[SerializerGroups]`) or `FluidTemplateListener` renders its `[Template]`.
5. **`ResponseEvent` (kernel.response)**
    * `CacheListener` applies HTTP cache headers, `SessionListener` persists session changes, and `WebProfilerListener` saves the `RequestProfile` and injects the web debug toolbar on HTML responses.
6. **`ExceptionEvent` (kernel.exception)**
    * If any step throws an exception (such as `ResourceNotFoundException`, `AuthenticationException`, `AccessDeniedException`, or validation errors), `ExceptionListener` converts it into an appropriate HTTP error response (`404`, `401`, `403`, `422`, or `500`).