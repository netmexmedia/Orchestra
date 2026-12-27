# Orchestra.Component.HttpKernel

Orchestra's event-driven HTTP request/response pipeline (`HttpKernel`), sub-request stack, controller argument resolution, and built-in HTTP lifecycle listeners.

## Dependencies
- `Orchestra.Contracts.HttpKernel`
- `Orchestra.Contracts.Security`
- `Orchestra.Contracts.Serializer`
- `Orchestra.Contracts.Validator`
- `Orchestra.Component.DependencyInjection`
- `Orchestra.Component.EventDispatcher`
- `Orchestra.Component.HttpFoundation`
- `Orchestra.Component.Routing`

## Basic Usage

```csharp
var kernel = new HttpKernel(dispatcher, container, argumentResolver);
var response = await kernel.HandleAsync(Request.Create("/items/7", HttpMethods.Get));
await kernel.TerminateAsync(request, response);
```

## Key Features & Extension Points
* Lifecycle Events: `RequestEvent`, `ControllerEvent`, `ViewEvent`, `ResponseEvent`, `ExceptionEvent`, `FinishRequestEvent`, and `TerminateEvent`.
* Sub-requests & `RequestStack`: Execute nested sub-requests via `HandleAsync(subRequest, HttpRequestType.SubRequest)` while inspecting `RequestStack.MainRequest`, `CurrentRequest`, and `ParentRequest`.
* Argument Value Resolvers (`IArgumentValueResolver`): `RequestValueResolver`, `RequestPayloadValueResolver` (`[MapRequestPayload]`), `QueryParameterValueResolver` (`[MapQueryParameter]`), `UploadedFileValueResolver`, `RequestAttributeValueResolver`, and `ServiceValueResolver`.
* Built-in Subscribers: `CorsListener` (`CorsOptions`), `RouterListener`, `SessionListener`, `RateLimitListener` (`[RateLimit]`), `JsonViewListener` (`[StatusCode]`, `[SerializerGroups]`), `CacheListener` (`[Cache]`), and `ExceptionListener`.

## Exceptions (`IHttpKernelException`)

| Exception                      | When Thrown                                                                           |
|--------------------------------|---------------------------------------------------------------------------------------|
| `HttpException`                | Base HTTP error carrying a status code and response headers.                          |
| `BadRequestHttpException`      | Malformed JSON body or missing required uploaded file (`400`).                        |
| `TooManyRequestsHttpException` | Controller rate limit exceeded (429 with Retry-After).                                |
| `ControllerViewException`      | A controller returns a non-`Response` value with no `ViewEvent` listener handling it. |
| `ArgumentResolutionException`  | A controller parameter cannot be resolved by any `IArgumentValueResolver`             |
