# FrameworkBundle

Core Symfony-inspired integration bundle for **Orchestra**—providing `OrchestraKernel`, schema-validated configuration (`FrameworkConfiguration`), Kestrel hosting extensions, routing, event dispatching, controller argument resolution, CORS handling, sub-requests, translation, asset mapping, validation, serialization, and CLI commands.

## Directory Structure

```text
FrameworkBundle/
├── Command/
│   ├── DebugContainerCommand.cs
│   └── DebugRouterCommand.cs
├── Controller/
│   └── AbstractController.cs
├── DependencyInjection/
│   ├── Compiler/
│   │   ├── RegisterArgumentResolversPass.cs
│   │   ├── RegisterCommandsPass.cs
│   │   ├── RegisterListenersPass.cs
│   │   ├── RegisterRoutesPass.cs
│   │   └── RegisterSubscribersPass.cs
│   ├── BundleExtension.cs
│   ├── FrameworkConfiguration.cs
│   ├── FrameworkExtension.cs
│   └── FrameworkParameters.cs
├── EventListener/
│   ├── ControllerContextListener.cs
│   └── LocaleListener.cs
├── Resources/
│   └── config/
│       ├── argument_resolvers.yaml
│       ├── listeners.yaml
│       └── services.yaml
├── FrameworkBundle.cs
├── IOrchestraBundle.cs
├── KestrelApplicationExtensions.cs
├── OrchestraApplication.cs
└── OrchestraKernel.cs
```

## Configuration
Configure the bundle in config/packages/framework.yaml:
```yaml
framework:
  secret: '%env(APP_SECRET)%'
  default_locale: en
  translations_path: translations
  assets_path: assets
  cors:
    enabled: true
    allowed_origins:
      - 'https://example.com'
    allowed_methods: [GET, POST, PUT, PATCH, DELETE, OPTIONS]
    allowed_headers: [Content-Type, Authorization]
    exposed_headers: [X-Total-Count]
    allow_credentials: true
    max_age: 3600
    path_prefix: /api
```

## Registered Services

| Service / Contract      | Implementation               | Description                                                                                         |
|-------------------------|------------------------------|-----------------------------------------------------------------------------------------------------|
| **IHttpKernel**         | **HttpKernel**               | Core HTTP request-to-response pipeline                                                              |
| **RequestStack**        | **RequestStack**             | AsyncLocal stack tracking `MainRequest`, `CurrentRequest`, and `ParentRequest`                      |
| **IEventDispatcher**    | **EventDispatcher**          | Priority-sorted sync & async event bus                                                              |
| **CorsListener**        | **CorsListener**             | Preflight OPTIONS and cross-origin response header subscriber (when `framework.cors.enabled: true`) |
| **ITranslator**         | **JsonFileTranslator**       | JSON-based localization using **%framework.translations_path%**                                     |
| **IAssetMapper**        | **LocalAssetMapper**         | Static asset resolution from **%framework.assets_path%**                                            |
| **IValidator**          | **DataAnnotationsValidator** | Model and payload validation                                                                        |
| **ISerializer**         | **GroupAwareJsonSerializer** | Serialization-group aware JSON serializer                                                           |
| **IHub**                | **InMemoryHub**              | Broadcast real-time pub/sub hub                                                                     |
| **ILockFactory**        | **InMemoryLockFactory**      | Distributed/local lock factory                                                                      |
| **IClock**              | **SystemClock**              | Injectable system clock abstraction                                                                 |
| **IExpressionLanguage** | **ExpressionEvaluator**      | Dynamic expression evaluator                                                                        |

## Service Tags
* **kernel.event_listener** : Binds a public listener method (**method**, **event**, **priority**) to **EventDispatcher.**
* **kernel.event_subscriber** : Registers an **IEventSubscriber** implementation on **EventDispatcher**.
* **controller.service_arguments** : Marks a controller class for **[Route]** discovery and DI autowiring.
* **controller.argument_value_resolver** : Registers an **IArgumentValueResolver** (**priority**).
* **console.command** : Registers a **Command** subclass (**name**, **description**) into **ConsoleApplication**.

## Console Commands
* debug:router : Displays all attribute- and YAML-registered routes, HTTP methods, paths, and target controllers.
* debug:container [filter] : Displays registered DI services, lifetimes, and attached tags.