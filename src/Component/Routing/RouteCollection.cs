using System.Collections;

namespace Orchestra.Component.Routing;

public class RouteCollection : IEnumerable<Route>
{
    private readonly Dictionary<string, Route> _routes = new(StringComparer.Ordinal);
    private readonly List<string> _order = [];

    public int Count => _routes.Count;

    public void Add(Route route)
    {
        ArgumentNullException.ThrowIfNull(route);
        Add(route.Name, route);
    }

    public void Add(string name, Route route)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(route);

        if (_routes.ContainsKey(name))
        {
            _order.Remove(name);
        }

        _routes[name] = route;
        _order.Add(name);
    }

    public IEnumerable<Route> All()
    {
        foreach (var name in _order)
        {
            if (_routes.TryGetValue(name, out var route))
                yield return route;
        }
    }

    public IReadOnlyList<Route> GetSortedRoutes()
    {
        // Higher priority wins; ties preserve insertion order
        return _order
            .Select((name, index) => (Route: _routes[name], Index: index))
            .OrderByDescending(x => x.Route.Priority)
            .ThenBy(x => x.Index)
            .Select(x => x.Route)
            .ToArray();
    }

    public Route? Get(string name) => _routes.GetValueOrDefault(name);

    public bool Remove(string name)
    {
        if (!_routes.Remove(name))
            return false;

        _order.Remove(name);
        return true;
    }

    public void AddCollection(RouteCollection collection)
    {
        ArgumentNullException.ThrowIfNull(collection);
        foreach (var route in collection.All())
        {
            Add(route.Name, route);
        }
    }

    public void AddPrefix(string prefix, IDictionary<string, object?>? defaults = null, IDictionary<string, string>? requirements = null)
    {
        var normalizedPrefix = prefix.Trim().Trim('/');
        if (string.IsNullOrEmpty(normalizedPrefix))
            return;

        normalizedPrefix = "/" + normalizedPrefix;

        foreach (var route in All())
        {
            route.Path = route.Path == "/"
                ? normalizedPrefix
                : normalizedPrefix + route.Path;

            if (defaults is not null)
                route.AddDefaults(defaults);
            if (requirements is not null)
                route.AddRequirements(requirements);
        }
    }

    public void AddNamePrefix(string namePrefix)
    {
        if (string.IsNullOrEmpty(namePrefix))
            return;

        var snapshot = All().ToArray();
        _routes.Clear();
        _order.Clear();

        foreach (var route in snapshot)
        {
            var newName = namePrefix + route.Name;
            var renamed = new Route(
                newName,
                route.Path,
                route.Methods,
                new Dictionary<string, object?>(route.Defaults),
                new Dictionary<string, string>(route.Requirements),
                route.Schemes,
                route.Host,
                new Dictionary<string, object?>(route.Options),
                route.Priority);

            Add(newName, renamed);
        }
    }

    public void AddDefaults(IDictionary<string, object?> defaults)
    {
        foreach (var route in All())
            route.AddDefaults(defaults);
    }

    public void AddRequirements(IDictionary<string, string> requirements)
    {
        foreach (var route in All())
            route.AddRequirements(requirements);
    }

    public void SetHost(string? pattern)
    {
        foreach (var route in All())
            route.Host = pattern;
    }

    public void SetSchemes(IEnumerable<string> schemes)
    {
        var list = schemes.ToArray();
        foreach (var route in All())
            route.SetSchemes(list);
    }

    public void SetMethods(IEnumerable<string> methods)
    {
        var list = methods.ToArray();
        foreach (var route in All())
            route.SetMethods(list);
    }

    public IEnumerator<Route> GetEnumerator() => All().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
