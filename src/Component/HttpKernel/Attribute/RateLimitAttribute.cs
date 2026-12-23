namespace Orchestra.Component.HttpKernel.Attribute;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class RateLimitAttribute(int limit, int windowSeconds = 60) : System.Attribute
{
    public int Limit { get; } = limit;
    public int WindowSeconds { get; } = windowSeconds;
}