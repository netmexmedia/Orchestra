namespace Orchestra.Bridge.Fluid.Attribute;

[AttributeUsage(AttributeTargets.Method)]
public class TemplateAttribute(string templatePath, int statusCode = 200) : System.Attribute
{
    public string TemplatePath { get; } = templatePath;
    public int StatusCode { get; } = statusCode;
}