using Orchestra.Component.Routing.Generator;
using Orchestra.Component.Routing.Matcher;
using Orchestra.Contracts.Routing;

namespace Orchestra.Component.Routing;

public class Router : IRouter
{
    private RequestContext _context;
    private readonly UrlMatcher _matcher;
    private readonly UrlGenerator _generator;

    public RouteCollection Routes { get; }

    public RequestContext Context
    {
        get => _context;
        set
        {
            _context = value ?? throw new ArgumentNullException(nameof(value));
            _matcher.Context = _context;
            _generator.Context = _context;
        }
    }

    public Router(RouteCollection routes, RequestContext? context = null)
    {
        Routes = routes ?? throw new ArgumentNullException(nameof(routes));
        _context = context ?? new RequestContext();
        _matcher = new UrlMatcher(Routes, _context);
        _generator = new UrlGenerator(Routes, _context);
    }

    public Dictionary<string, object?> Match(string pathInfo) =>
        _matcher.Match(pathInfo);

    public Dictionary<string, object?> Match(string pathInfo, string httpMethod) =>
        _matcher.Match(pathInfo, httpMethod);

    public string Generate(
        string name,
        IDictionary<string, object?>? parameters = null,
        ReferenceType referenceType = ReferenceType.AbsolutePath) =>
        _generator.Generate(name, parameters, referenceType);
}