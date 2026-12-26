# Orchestra.Component.Routing

Maps incoming HTTP request paths and methods to controller actions via regex compilation, attribute discovery, YAML route loaders, and reverse URL generation.

## Dependencies
- `Orchestra.Contracts.Config`

## Basic Usage

```csharp
var routes = AttributeRouteLoader.LoadFromTypes([typeof(ArticleController)]);
var matcher = new UrlMatcher(routes);
var generator = new UrlGenerator(routes);

var attributes = matcher.Match("/articles/42", "GET");
var url = generator.Generate("article_show", new Dictionary<string, object?> { ["id"] = 42 });
```

## Key Features & Extension Points
* `[Route]` & `AttributeRouteLoader`: Supports class-level route prefixes, HTTP method restrictions, defaults, and inline `{param<\d+>}` regex constraints.
* `YamlRouteLoader`: Loads `routes.yaml` and `routes_{env}.yaml` definitions mapping `Namespace.Controller::Method`.
* `UrlMatcher` & `UrlGenerator`: Forward path matching and reverse URL generation with automatic query-string serialization for extra parameters.

## Exceptions (`IRoutingException`)

| Exception                   | When Thrown                                                                              |
|-----------------------------|------------------------------------------------------------------------------------------|
| `ResourceNotFoundException` | No configured route matches the requested URI path.                                      |
| `MethodNotAllowedException` | A route matches the URI path, but the HTTP method is disallowed.                         |
| `RouteNotFoundException`    | Reverse URL generation fails due to an unknown route name or missing required parameter. |
