using System.Text.Json.Serialization;

namespace Orchestra.Component.ExpressionLanguage;

public class Expression
{
    [JsonPropertyName("expression")]
    public string RawExpression { get; }

    [JsonConstructor]
    public Expression(string rawExpression)
    {
        ArgumentNullException.ThrowIfNull(rawExpression);
        RawExpression = rawExpression;
    }

    public override string ToString() => RawExpression;
}