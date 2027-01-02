namespace Orchestra.Contracts.Routing;

public interface IRequestContextAware
{
    RequestContext Context { get; set; }
}