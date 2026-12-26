# Orchestra.Component.HttpFoundation

An object-oriented HTTP abstraction layer providing `Request`, `Response`, `JsonResponse`, `RedirectResponse`, `ParameterBag`, `UploadedFile`, and session contracts.

## Dependencies
- None (standalone BCL library)

## Basic Usage

```csharp
var request = Request.Create(
    "/api/users",
    HttpMethods.Post,
    headers: new Dictionary<string, object?> { [HttpHeaders.ContentType] = MediaTypes.ApplicationJsonUtf8 },
    content: "{\"name\":\"Ada\"}");

var response = new JsonResponse(new { Status = "created" }, HttpStatusCodes.Created);
```

## Key Features & Extension Points
* `Request` & `Response`: Framework-agnostic HTTP primitives with `ParameterBag` collections (`Query`, `Post`, `Files`, `Cookies`, `Headers`, `Attributes`).
* Specialized Responses: `JsonResponse` (camelCase JSON serialization) and `RedirectResponse` (`Location` header management).
* `UploadedFile`: Safe stream-backed file abstraction with `MoveAsync(...)`.
* HTTP Constants: `HttpHeaders`, `MediaTypes`, `HttpMethods`, and `HttpStatusCodes`.

## Exceptions (`IHttpFoundationException`)

| Exception                  | When Thrown                                                      |
|----------------------------|------------------------------------------------------------------|
| `HttpFoundationException`  | Base exception for HTTP abstraction errors.                      |
| `InvalidRedirectException` | A `RedirectResponse` is created with a null or empty target URL. |
| `FileUploadException`      | Moving an `UploadedFile` to disk fails due to an I/O error.      |
