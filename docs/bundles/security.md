# SecurityBundle Guide

**SecurityBundle** provides stateless and session-based authentication, password hashing, voters, access decision management, CSRF protection, role hierarchies, URL pattern access control, controller security helpers, and the `is_granted()` expression function.

## Table of Contents

- [Configuration](#configuration)
- [Password Hashing & User Providers](#password-hashing--user-providers)
- [Implementing a Custom Authenticator](#implementing-a-custom-authenticator)
- [Custom Voters & `[IsGranted]`](#custom-voters--isgranted)
- [CSRF Protection](#csrf-protection)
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

Define role inheritance, access decision strategy, firewalls, and URL rules in `config/packages/security.yaml` (validated automatically against `SecurityConfiguration`):
```yaml
security:
  role_hierarchy:
    ROLE_SUPER_ADMIN: [ROLE_ADMIN]
    ROLE_ADMIN: [ROLE_USER]

  access_decision_manager:
    strategy: affirmative # affirmative | consensus | unanimous
    allow_if_all_abstain: false

  firewalls:
    main:
      pattern: ^/
      security: true
      stateless: false

  access_control:
    - { path: ^/admin, roles: ROLE_ADMIN }
    - { path: ^/profile, roles: ROLE_USER }
```

## Password Hashing & User Providers
`SecurityBundle` registers `IPasswordHasher` (`Pbkdf2PasswordHasher`) and `IPasswordHasherFactory` (`PasswordHasherFactory`) automatically. Pair them with `IUserProvider` (such as `InMemoryUserProvider` or an Entity Framework user provider) and `JsonLoginAuthenticator`, `FormLoginAuthenticator`, or `AccessTokenAuthenticator` (`IAccessTokenHandler`).

## Implementing a Custom Authenticator
Implement `IAuthenticator` to authenticate incoming requests from headers, API tokens, or credentials:
```csharp
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Security.Authentication;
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

Any service implementing `IAuthenticator` is autoconfigured with `security.authenticator` (or register it explicitly in `config/services.yaml`):
```yaml
services:
  App.Security.ApiTokenAuthenticator:
    class: App.Security.ApiTokenAuthenticator
    tags:
      - security.authenticator
```

## Custom Voters & [IsGranted]
Extend `Voter<TSubject>` (or implement `IVoter`) to encapsulate domain-specific authorization rules. `SecurityBundle` autoconfigures every `IVoter` into `AccessDecisionManager`:
```csharp
using Orchestra.Component.Security.Authorization;
using Orchestra.Contracts.Security;

namespace App.Security;

public sealed class PostOwnerVoter : Voter<Post>
{
    protected override bool Supports(string attribute, object? subject)
        => attribute == "POST_EDIT" && subject is Post;

    protected override bool VoteOnAttribute(string attribute, Post subject, IUser? user)
        => user is not null && subject.AuthorId == user.UserIdentifier;
}
```
Protect controller actions with `[IsGranted("POST_EDIT", SubjectParameterName = "post")]` or expression attributes like `[IsGranted("user != null and subject.AuthorId == user.UserIdentifier", SubjectParameterName = "post")]`.

## CSRF Protection
Inject `ICsrfTokenManager` (`SessionCsrfTokenManager`) to generate tokens (`GetToken("delete_item")`) and decorate state-changing controller actions with `[ValidateCsrfToken("delete_item")]` to validate _token form fields or `X-CSRF-Token` headers automatically.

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