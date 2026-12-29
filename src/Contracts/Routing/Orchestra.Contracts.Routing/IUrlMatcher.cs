namespace Orchestra.Contracts.Routing;

public interface IUrlMatcher : IRequestContextAware
{
    Dictionary<string, object?> Match(string pathInfo);
}