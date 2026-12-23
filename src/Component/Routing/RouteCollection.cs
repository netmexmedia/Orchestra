namespace Orchestra.Component.Routing;

public class RouteCollection
{
    private readonly Dictionary<string, Route> _routes = new(StringComparer.Ordinal);

    public void Add(Route route) => _routes[route.Name] = route;

    public IEnumerable<Route> All() => _routes.Values;

    public Route? Get(string name) => _routes.GetValueOrDefault(name);
}