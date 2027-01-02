using System.Globalization;
using Orchestra.Component.Config.Loader;
using Orchestra.Component.Routing;
using Orchestra.Component.Routing.Generator;
using Orchestra.Component.Routing.Loader;
using Orchestra.Component.Routing.Matcher;
using Orchestra.Contracts.Routing;
using Orchestra.Contracts.Routing.Attribute;
using Orchestra.Contracts.Routing.Exception;
using Xunit;
using Router = Orchestra.Component.Routing.Router;

namespace Orchestra.Tests.Component.Routing;

[Route("/articles")]
public sealed class ArticleController
{
    [Route("/{id<\\d+>}", name: "article_show", methods: ["GET"])]
    public string Show(int id) => $"Article {id}";

    [Route("", name: "article_create", methods: ["POST"])]
    public string Create() => "Created";

    [Route("/archive/{year}/{page}", name: "article_archive", Requirements = ["year=\\d{4}", "page=\\d+"], Defaults = ["page=1"])]
    public string Archive(int year, int page) => $"{year}:{page}";
}

public sealed class AdminArticleController
{
    [Route("/admin/articles")]
    public string Index() => "Admin";
}

public sealed class ApiArticleController
{
    [Route("/api/articles")]
    public string Index() => "Api";
}

public class RoutingTests : IDisposable
{
    private readonly string _tempDir;

    public RoutingTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"orchestra_rt_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public void AttributeRouteLoader_And_UrlMatcher_MatchesInlineRegexAndMethods()
    {
        var routes = AttributeRouteLoader.LoadFromTypes([typeof(ArticleController)]);
        var matcher = new UrlMatcher(routes);

        var matched = matcher.Match("/articles/42", "GET");

        Assert.Equal("article_show", matched[RoutingKeys.RouteAttribute]);
        Assert.Equal("42", matched["id"]);
        Assert.IsType<ControllerReference>(matched[RoutingKeys.ControllerAttribute]);

        var createMatch = matcher.Match("/articles", "POST");
        Assert.Equal("article_create", createMatch[RoutingKeys.RouteAttribute]);
    }

    [Fact]
    public void AttributeRouteLoader_AvoidsAutoNameCollisionsAcrossControllers()
    {
        var routes = AttributeRouteLoader.LoadFromTypes([typeof(AdminArticleController), typeof(ApiArticleController)]);
        Assert.Equal(2, routes.Count);
    }

    [Fact]
    public void UrlMatcher_SupportsOptionalTrailingPlaceholdersWithDefaults()
    {
        var routes = AttributeRouteLoader.LoadFromTypes([typeof(ArticleController)]);
        var matcher = new UrlMatcher(routes);

        var defaultPageMatch = matcher.Match("/articles/archive/2026", "GET");
        Assert.Equal("article_archive", defaultPageMatch[RoutingKeys.RouteAttribute]);
        Assert.Equal("2026", defaultPageMatch["year"]);
        Assert.Equal("1", defaultPageMatch["page"]);

        var explicitPageMatch = matcher.Match("/articles/archive/2026/3", "GET");
        Assert.Equal("3", explicitPageMatch["page"]);
    }

    [Fact]
    public void UrlMatcher_SupportsHeadFallbackToGet_And_ThrowsMethodNotAllowed()
    {
        var routes = AttributeRouteLoader.LoadFromTypes([typeof(ArticleController)]);
        var matcher = new UrlMatcher(routes);

        var headMatch = matcher.Match("/articles/42", "HEAD");
        Assert.Equal("article_show", headMatch[RoutingKeys.RouteAttribute]);

        var ex = Assert.Throws<MethodNotAllowedException>(() => matcher.Match("/articles/42", "DELETE"));
        Assert.IsAssignableFrom<IRoutingException>(ex);
        Assert.Contains("GET", ex.AllowedMethods);
    }

    [Fact]
    public void UrlMatcher_ThrowsResourceNotFoundException_WhenNoRouteMatches()
    {
        var routes = AttributeRouteLoader.LoadFromTypes([typeof(ArticleController)]);
        var matcher = new UrlMatcher(routes);

        var ex = Assert.Throws<ResourceNotFoundException>(() => matcher.Match("/articles/not-a-number", "GET"));
        Assert.IsAssignableFrom<IRoutingException>(ex);
    }

    [Fact]
    public void UrlMatcher_SupportsPriorityHostAndSchemeConstraints()
    {
        var routes = new RouteCollection();
        routes.Add(new Route("catch_all", "/items/{slug}", priority: 0));
        routes.Add(new Route("special_item", "/items/featured", priority: 10));
        routes.Add(new Route(
            "tenant_dashboard",
            "/dashboard",
            schemes: ["https"],
            host: "{tenant}.orchestra.local",
            requirements: new Dictionary<string, string> { ["tenant"] = "[a-z0-9-]+" }));

        var context = new RequestContext(host: "acme.orchestra.local", scheme: "https");
        var matcher = new UrlMatcher(routes, context);

        var featured = matcher.Match("/items/featured", "GET");
        Assert.Equal("special_item", featured[RoutingKeys.RouteAttribute]);

        var tenantMatch = matcher.Match("/dashboard", "GET");
        Assert.Equal("tenant_dashboard", tenantMatch[RoutingKeys.RouteAttribute]);
        Assert.Equal("acme", tenantMatch["tenant"]);

        context.SetScheme("http");
        Assert.Throws<ResourceNotFoundException>(() => matcher.Match("/dashboard", "GET"));
    }

    [Fact]
    public void RouteCompiler_RejectsDuplicatePlaceholders()
    {
        var route = new Route("dup", "/users/{id}/posts/{id}");
        Assert.Throws<InvalidOperationException>(() => route.Compile());
    }

    [Fact]
    public void UrlGenerator_SubstitutesParameters_OmitsTrailingDefaults_And_AppendsQueryString()
    {
        var routes = new RouteCollection();
        routes.Add(new Route(
            "user_posts",
            "/users/{username}/posts/{page}",
            defaults: new Dictionary<string, object?> { ["page"] = 1 },
            requirements: new Dictionary<string, string> { ["page"] = "\\d+" }));

        var generator = new UrlGenerator(routes);

        // Trailing parameter matching default value is omitted cleanly
        var urlWithDefault = generator.Generate("user_posts", new Dictionary<string, object?> { ["username"] = "ada" });
        Assert.Equal("/users/ada/posts", urlWithDefault);

        var urlWithExplicitDefault = generator.Generate("user_posts", new Dictionary<string, object?> { ["username"] = "ada", ["page"] = 1 });
        Assert.Equal("/users/ada/posts", urlWithExplicitDefault);

        var urlWithQuery = generator.Generate("user_posts", new Dictionary<string, object?>
        {
            ["username"] = "ada",
            ["page"] = 2,
            ["sort"] = "desc",
            ["tags"] = new[] { "dotnet", "symfony" }
        });
        Assert.Equal("/users/ada/posts/2?sort=desc&tags%5B%5D=dotnet&tags%5B%5D=symfony", urlWithQuery);

        Assert.Throws<RouteNotFoundException>(() => generator.Generate("missing_route"));
        Assert.Throws<MissingMandatoryParametersException>(() => generator.Generate("user_posts"));
        Assert.Throws<InvalidParameterException>(() => generator.Generate("user_posts", new Dictionary<string, object?>
        {
            ["username"] = "ada",
            ["page"] = "abc"
        }));
    }

    [Fact]
    public void UrlGenerator_SupportsAllReferenceTypes_And_InvariantCultureFormatting()
    {
        var routes = new RouteCollection();
        routes.Add(new Route("product_detail", "/catalog/products/{id}", schemes: ["https"], host: "{region}.shop.orchestra.local"));

        var context = new RequestContext(
            baseUrl: "/app",
            host: "eu.shop.orchestra.local",
            scheme: "http",
            pathInfo: "/catalog/categories/books");

        var generator = new UrlGenerator(routes, context);

        // Scheme mismatch forces full URL with https
        var schemeForced = generator.Generate("product_detail", new Dictionary<string, object?> { ["id"] = 7, ["region"] = "eu" });
        Assert.Equal("https://" + "eu.shop.orchestra.local/app/catalog/products/7", schemeForced);

        // Invariant culture check for decimals
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("nl-NL");
            routes.Add(new Route("price_filter", "/filter/{minPrice}"));
            var url = generator.Generate("price_filter", new Dictionary<string, object?> { ["minPrice"] = 12.5m });
            Assert.Equal("/app/filter/12.5", url);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }

        // Relative path calculation
        routes.Add(new Route("item_edit", "/catalog/items/edit"));
        context.SetScheme("https");
        var relative = generator.Generate("item_edit", referenceType: ReferenceType.RelativePath);
        Assert.Equal("../items/edit", relative);

        var network = generator.Generate("item_edit", referenceType: ReferenceType.NetworkPath);
        Assert.Equal("//eu.shop.orchestra.local/app/catalog/items/edit", network);
    }

    [Fact]
    public void YamlRouteLoader_LoadsRoutes_ImportsResources_And_DetectsCycles()
    {
        var controllerName = typeof(ArticleController).FullName!;

        File.WriteAllText(Path.Combine(_tempDir, "admin_routes.yaml"),
            "users:\n" +
            "  path: /users/{id}\n" +
            $"  controller: {controllerName}::Show\n" +
            "  methods: [GET]\n" +
            "  requirements:\n" +
            "    id: '\\d+'\n");

        File.WriteAllText(Path.Combine(_tempDir, "routes.yaml"),
            "yaml_article_show:\n" +
            "  path: /yaml/articles/{id}\n" +
            $"  controller: {controllerName}::Show\n" +
            "  methods: [GET]\n" +
            "  requirements:\n" +
            "    id: '\\d+'\n" +
            "admin_import:\n" +
            "  resource: admin_routes.yaml\n" +
            "  prefix: /admin\n" +
            "  name_prefix: admin_\n");

        var loader = new YamlRouteLoader(new YamlDotNetFileParser(), new AppDomainTypeResolver());
        var routes = loader.Load(_tempDir, "dev");
        var router = new Router(routes);

        var matched = router.Match("/yaml/articles/99", "GET");
        Assert.Equal("yaml_article_show", matched[RoutingKeys.RouteAttribute]);
        Assert.Equal("99", matched["id"]);

        var adminMatched = router.Match("/admin/users/7", "GET");
        Assert.Equal("admin_users", adminMatched[RoutingKeys.RouteAttribute]);
        Assert.Equal("/admin/users/7", router.Generate("admin_users", new Dictionary<string, object?> { ["id"] = 7 }));

        // Circular reference check
        File.WriteAllText(Path.Combine(_tempDir, "cycle_a.yaml"),
            "b:\n" +
            "  resource: cycle_b.yaml\n");
        File.WriteAllText(Path.Combine(_tempDir, "cycle_b.yaml"),
            "a:\n" +
            "  resource: cycle_a.yaml\n");

        Assert.Throws<RouteCircularReferenceException>(() => loader.LoadFile(Path.Combine(_tempDir, "cycle_a.yaml")));
    }
}
