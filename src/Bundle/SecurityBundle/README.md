# SecurityBundle

Symfony-inspired authentication, password hashing, voters, access decision manager, CSRF protection, firewall, role hierarchy, and access-control bundle for **Orchestra**.

## Directory Structure

```text
SecurityBundle/
├── DependencyInjection/
│   ├── Compiler/
│   │   ├── RegisterAuthenticatorsPass.cs
│   │   └── RegisterVotersPass.cs
│   ├── SecurityConfiguration.cs
│   ├── SecurityExtension.cs
│   ├── SecurityParameters.cs
│   └── SecurityTags.cs
├── Resources/
│   └── config/
│       └── security.yaml
└── SecurityBundle.cs
```

## Configuration
Configure firewalls, role hierarchy, and URL access rules in `config/packages/security.yaml` (validated automatically against `SecurityConfiguration`):
```yaml
security:
  role_hierarchy:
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
    - { path: ^/member, roles: ROLE_USER }
```

## Registered Services

| Service / Contract         | Implementation             | Description                                                                                                        |
|----------------------------|----------------------------|--------------------------------------------------------------------------------------------------------------------|
| `SecurityContext`          | `SecurityContext`          | Holds the active IUser and delegates `IsGranted(attr, subject)` to `AccessDecisionManager`                         |
| `AccessDecisionManager`    | `AccessDecisionManager`    | Aggregates IVoter decisions using `Affirmative`, `Consensus`, or `Unanimous` strategy                              |
| `RoleVoter`                | `RoleVoter`                | Evaluates `ROLE_*`, `PUBLIC_ACCESS`, `IS_AUTHENTICATED_FULLY`, and `RoleHierarchy`                                 |
| `ExpressionVoter`          | `ExpressionVoter`          | Evaluates dynamic expression grants (`user`, `subject`, `roles`, `is_granted(...)`)                                |
| `IPasswordHasher`          | `Pbkdf2PasswordHasher`     | PBKDF2-HMAC-SHA512 password hasher with constant-time verification and rehash checks                               |
| `IPasswordHasherFactory`   | `PasswordHasherFactory`    | Resolves per-user-type IPasswordHasher instances                                                                   |
| `ICsrfTokenManager`        | `SessionCsrfTokenManager`  | Generates and validates per-form cryptographic CSRF tokens in the active session                                   |
| `SessionAuthenticator`     | `SessionAuthenticator`     | Authenticates users persisted in the HTTP session                                                                  |
| `AccessTokenAuthenticator` | `AccessTokenAuthenticator` | Authenticates `Authorization: Bearer <token>` requests when `IAccessTokenHandler` & `IUserProvider` are registered |
| `FirewallListener`         | `FirewallListener`         | Enforces firewalls, authenticators, `access_control`, `[IsGranted]`, and `[ValidateCsrfToken]`                     |
| `CurrentUserValueResolver` | `CurrentUserValueResolver` | Injects the authenticated IUser into controller actions                                                            |

## Service Tags
* `security.authenticator` : Registers an `IAuthenticator` implementation into the firewall authenticator chain (any service implementing `IAuthenticator` is also autoconfigured).
* `security.voter` : Registers an `IVoter` implementation into `AccessDecisionManager` (any service implementing `IVoter` is also autoconfigured).