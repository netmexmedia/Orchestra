using Orchestra.Component.Config.Loader;
using Orchestra.Component.Routing;
using Orchestra.Component.Routing.Attribute;
using Orchestra.Component.Routing.Exception;
using Orchestra.Component.Routing.Generator;
using Orchestra.Component.Routing.Loader;
using Orchestra.Component.Routing.Matcher;
using Xunit;

namespace Orchestra.Tests.Component.Routing;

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

    [Route("/articles")]
    public sealed class ArticleController
    {
        [Route("/{id<\\d+>}", name: "article_show", methods: ["GET"])]
        public string Show(int id) => $"Article {id}";

        [Route("/", name: "article_create", methods: ["POST"])]
        public string Create() => "Created";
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
    }

    [Fact]
    public void UrlMatcher_ThrowsMethodNotAllowedException_WhenPathMatchesWithWrongMethod()
    {
        var routes = AttributeRouteLoader.LoadFromTypes([typeof(ArticleController)]);
        var matcher = new UrlMatcher(routes);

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
    public void UrlGenerator_SubstitutesParameters_And_AppendsQueryString()
    {
        var routes = new RouteCollection();
        routes.Add(new Route("user_posts", "/users/{username}/posts/{page}", defaults: new Dictionary<string, object?> { ["page"] = 1 }));

        var generator = new UrlGenerator(routes);

        var urlWithDefault = generator.Generate("user_posts", new Dictionary<string, object?> { ["username"] = "ada" });
        Assert.Equal("/users/ada/posts/1", urlWithDefault);

        var urlWithQuery = generator.Generate("user_posts", new Dictionary<string, object?>
        {
            ["username"] = "ada",
            ["page"] = 2,
            ["sort"] = "desc"
        });
        Assert.Equal("/users/ada/posts/2?sort=desc", urlWithQuery);

        var ex = Assert.Throws<RouteNotFoundException>(() => generator.Generate("missing_route"));
        Assert.IsAssignableFrom<IRoutingException>(ex);
    }

    [Fact]
    public void YamlRouteLoader_LoadsRoutesFromYamlFiles()
    {
        File.WriteAllText(Path.Combine(_tempDir, "routes.yaml"), $$"""
                                                                   yaml_article_show:
                                                                     path: /yaml/articles/{id}
                                                                     controller: {{typeof(ArticleController).FullName}}::Show
                                                                     methods: [GET]
                                                                     requirements:
                                                                       id: \d+
                                                                   """);


        var loader = new YamlRouteLoader(new YamlDotNetFileParser(), new AppDomainTypeResolver());
        var routes = loader.Load(_tempDir, "dev");
        var matcher = new UrlMatcher(routes);

        var matched = matcher.Match("/yaml/articles/99", "GET");
        Assert.Equal("yaml_article_show", matched[RoutingKeys.RouteAttribute]);
        Assert.Equal("99", matched["id"]);
    }
}
