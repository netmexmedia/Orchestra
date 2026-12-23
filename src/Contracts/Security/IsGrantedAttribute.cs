namespace Orchestra.Contracts.Security;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class IsGrantedAttribute(string role) : Attribute
{
    public string Role { get; } = role;
}
