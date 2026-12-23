namespace Orchestra.Bridge.Fluid;

[AttributeUsage(AttributeTargets.Method)]
public class TemplateAttribute(string templatePath, int statusCode = 200) : Attribute
{
    public string TemplatePath { get; } = templatePath;
    public int StatusCode { get; } = statusCode;
}