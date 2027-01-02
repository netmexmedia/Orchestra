using System.Text.Json;

namespace Orchestra.Component.Serializer.NameConverter;

public sealed class CamelCaseNameConverter : INameConverter
{
    public string Normalize(string propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
            return propertyName;

        return JsonNamingPolicy.CamelCase.ConvertName(propertyName);
    }

    public string Denormalize(string propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
            return propertyName;

        return char.ToUpperInvariant(propertyName[0]) + propertyName[1..];
    }
}