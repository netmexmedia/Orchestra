namespace Orchestra.Contracts.Security;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class IsGrantedAttribute(string attribute) : Attribute
{
    public string Attribute { get; } = attribute;
    public string Role => Attribute;
    public string? SubjectParameterName { get; set; }
    public string? Message { get; set; }
}