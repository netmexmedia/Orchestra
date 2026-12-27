namespace Orchestra.Contracts.Security;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class ValidateCsrfTokenAttribute(
    string tokenId = "submit",
    string fieldName = "_token",
    string headerName = "X-CSRF-Token") : Attribute
{
    public string TokenId { get; } = tokenId;
    public string FieldName { get; } = fieldName;
    public string HeaderName { get; } = headerName;
}