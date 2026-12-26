# SecurityBundle Guide

**SecurityBundle** provides stateless and session-based authentication, role hierarchies, URL pattern access control, controller security helpers, and the `is_granted()` expression function.

## Table of Contents

- [Configuration](#configuration)
- [Implementing a Custom Authenticator](#implementing-a-custom-authenticator)
- [Securing Controllers & Routes](#securing-controllers--routes)
- [Expression Language (`is_granted`)](#expression-language-is_granted)

---

## Configuration

Enable `SecurityBundle` in `config/bundles.yaml`:

```yaml
bundles:
  Orchestra.Bundle.FrameworkBundle.FrameworkBundle: [all]
  Orchestra.Bundle.SecurityBundle.SecurityBundle: [all]
```

Define role inheritance, firewalls, and URL rules in `config/packages/security.yaml`:
```yaml
security:
  role_hierarchy:
    ROLE_SUPER_ADMIN: [ROLE_ADMIN]
    ROLE_ADMIN: [ROLE_USER]

  firewalls:
    main:
      pattern: ^/
      security: true
      stateless: false

  access_control:
    - { path: ^/admin, roles: ROLE_ADMIN }
    - { path: ^/profile, roles: ROLE_USER }
```

## Implementing a Custom Authenticator
Implement `IAuthenticator` to authenticate incoming requests from headers, API tokens, or credentials:
```csharp
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Security;
using Orchestra.Contracts.Security;

namespace App.Security;

public sealed class ApiTokenAuthenticator : IAuthenticator
{
    public bool Supports(Request request)
        => request.Headers.Has("X-Auth-Token");

    public Task<IUser> AuthenticateAsync(Request request, CancellationToken cancellationToken = default)
    {
        var token = request.Headers.Get<string>("X-Auth-Token")!;
        // Validate token and return an IUser implementation
        throw new NotImplementedException();
    }
}
```

Register your authenticator in `config/services.yaml`:
```yaml
services:
  App.Security.ApiTokenAuthenticator:
    class: App.Security.ApiTokenAuthenticator
    tags:
      - security.authenticator
```

## Securing Controllers & Routes
Inside any `AbstractController`, use `GetUser()`, `IsGranted()`, `DenyAccessUnlessGranted()`, `LoginUser()`, and `Logout()`:
```csharp
using Orchestra.Bundle.FrameworkBundle.Controller;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Routing.Attribute;

namespace App.Controller;

public sealed class AdminController : AbstractController
{
    [Route("/admin/dashboard", Name = "admin_dashboard", Methods = ["GET"])]
    public Response Dashboard()
    {
        DenyAccessUnlessGranted("ROLE_ADMIN");
        return Json(new { user = GetUser()?.UserIdentifier });
    }
}
```

## Expression Language (`is_granted`)
`SecurityBundle` registers `is_granted(role)` on `IExpressionLanguage` during boot so security expressions can evaluate against the active `SecurityContext`:
```csharp
var allowed = expressionLanguage.Evaluate<bool>("is_granted('ROLE_ADMIN')");
```