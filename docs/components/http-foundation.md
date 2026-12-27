# Orchestra.Component.HttpFoundation

An object-oriented HTTP abstraction layer providing `Request`, `Response`, `JsonResponse`, `RedirectResponse`, `BinaryFileResponse`, `StreamedResponse`, `Cookie`, `ParameterBag`, `UploadedFile`, content negotiation, and session contracts.

## Dependencies
- None (standalone BCL library)

## Basic Usage

```csharp
var request = Request.Create(
    "/api/users",
    HttpMethods.Post,
    headers: new Dictionary<string, object?>
    {
        [HttpHeaders.ContentType] = MediaTypes.ApplicationJsonUtf8,
        [HttpHeaders.Accept] = "application/json, text/html;q=0.8"
    },
    content: "{\"name\":\"Ada\"}");

var response = new JsonResponse(new { Status = "created" }, HttpStatusCodes.Created);
response.SetCookie(Cookie.Create("session_id", "abc123", sameSite: SameSiteMode.Strict, secure: true));
```

## Key Features & Extension Points
* `Request` & `Response`: Framework-agnostic HTTP primitives with `ParameterBag` collections (`Query`, `Post`, `Files`, `Cookies`, `Headers`, `Attributes`) and `SetCookie(...)` / `RemoveCookie(...)`.
* Specialized Responses: `JsonResponse` (camelCase JSON serialization), `RedirectResponse` (`Location` header management), `BinaryFileResponse` (file streaming with automatic MIME detection, `Content-Disposition`, `ETag`, and Last-Modified), and `StreamedResponse` (callback-driven chunked output).
* Structured `Cookie`: RFC 6265 cookie representation with `Expires`, `MaxAge`, `Path`, `Domain`, `Secure`, `HttpOnly`, `SameSiteMode`, `Partitioned`, `ToHeaderValue()`, and `Cookie.Parse(...)`.
* Content Negotiation: `AcceptHeaderParser`, `Request.GetAcceptableContentTypes()`, `Request.Accepts(...)`, `Request.GetPreferredFormat(...)`, and `Request.PrefersJson()`.
* `UploadedFile`: Safe stream-backed file abstraction with `MoveAsync(...)`.
* HTTP Constants: `HttpHeaders`, `MediaTypes`, `HttpMethods`, and `HttpStatusCodes`.

## Exceptions (`IHttpFoundationException`)

| Exception                             | When Thrown                                                      |
|---------------------------------------|------------------------------------------------------------------|
| `HttpFoundationException`             | Base exception for HTTP abstraction errors.                      |
| `InvalidRedirectException`            | A `RedirectResponse` is created with a null or empty target URL. |
| `FileUploadException`                 | Moving an `UploadedFile` to disk fails due to an I/O error.      |
| `FileNotFoundHttpFoundationException` | A `BinaryFileResponse` is initialized with a non-existent file.  |
