namespace Orchestra.Component.HttpKernel.Attribute;

[AttributeUsage(AttributeTargets.Parameter)]
public class MapRequestPayloadAttribute(bool validate = true) : System.Attribute
{
    public bool Validate { get; } = validate;
}