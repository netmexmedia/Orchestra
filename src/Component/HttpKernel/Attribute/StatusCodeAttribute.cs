namespace Orchestra.Component.HttpKernel.Attribute;

[AttributeUsage(AttributeTargets.Method)]
public class StatusCodeAttribute(int statusCode) : System.Attribute
{
    public int StatusCode { get; } = statusCode;
}