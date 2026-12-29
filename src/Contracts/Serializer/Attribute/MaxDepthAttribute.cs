namespace Orchestra.Contracts.Serializer.Attribute;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class MaxDepthAttribute : System.Attribute
{
    public MaxDepthAttribute(int maxDepth)
    {
        if (maxDepth < 0)
            throw new ArgumentOutOfRangeException(nameof(maxDepth), "Max depth must be non-negative.");

        MaxDepth = maxDepth;
    }

    public int MaxDepth { get; }
}