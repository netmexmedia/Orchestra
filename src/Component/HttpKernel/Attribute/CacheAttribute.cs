namespace Orchestra.Component.HttpKernel.Attribute;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class CacheAttribute(int maxAge, bool isPublic = true, bool etag = true) : System.Attribute
{
    public int MaxAge { get; } = maxAge;
    public bool IsPublic { get; } = isPublic;
    public bool ETag { get; } = etag;
}