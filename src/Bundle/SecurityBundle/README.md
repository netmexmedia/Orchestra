# SecurityBundle

Symfony-inspired authentication, firewall, role hierarchy, and access-control bundle for **Orchestra**.

## Directory Structure

```text
SecurityBundle/
├── DependencyInjection/
│   ├── Compiler/
│   │   └── RegisterAuthenticatorsPass.cs
│   ├── SecurityExtension.cs
│   ├── SecurityParameters.cs
│   └── SecurityTags.cs
├── Resources/
│   └── config/
│       └── security.yaml
└── SecurityBundle.cs
```

## Configuration
Configure firewalls, role hierarchy, and URL access rules in `config/packages/security.yaml`:
```yaml
security:
  role_hierarchy:
    ROLE_ADMIN: [ROLE_USER]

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
Configure firewalls, role hierarchy, and URL access rules in `config/packages/security.yaml`:

```yaml
security:
  role_hierarchy:
    ROLE_ADMIN: [ROLE_USER]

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

| Service / Contract           | Implementation               | Description                                                                  |
|------------------------------|------------------------------|------------------------------------------------------------------------------|
| **SecurityContext**          | **SecurityContext**          | Holds the active **IUser** and evaluates roles via **RoleHierarchy**         |
| **SessionAuthenticator**     | **SessionAuthenticator**     | Authenticates users persisted in the HTTP session                            |
| **FirewallListener**         | **FirewallListener**         | Enforces firewalls, authenticators, and **access_control** rules on requests |
| **CurrentUserValueResolver** | **CurrentUserValueResolver** | Injects the authenticated IUser into controller actions                      |

## Service Tags
* **security.authenticator** : Registers an **IAuthenticator** implementation into the firewall authenticator chain (any service implementing **IAuthenticator** is also discovered automatically).
