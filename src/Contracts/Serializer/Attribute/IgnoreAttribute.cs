namespace Orchestra.Contracts.Serializer.Attribute;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class IgnoreAttribute : System.Attribute;