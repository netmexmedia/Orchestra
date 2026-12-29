using System.Text;

namespace Orchestra.Component.Serializer.NameConverter;

public sealed class CamelCaseToSnakeCaseNameConverter : INameConverter
{
    public string Normalize(string propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
            return propertyName;

        var sb = new StringBuilder(propertyName.Length + 4);
        for (var i = 0; i < propertyName.Length; i++)
        {
            var c = propertyName[i];
            if (char.IsUpper(c))
            {
                if (i > 0)
                {
                    var prevIsLowerOrDigit = char.IsLower(propertyName[i - 1]) || char.IsDigit(propertyName[i - 1]);
                    var nextIsLower = i + 1 < propertyName.Length && char.IsLower(propertyName[i + 1]);
                    if (prevIsLowerOrDigit || nextIsLower)
                        sb.Append('_');
                }
                sb.Append(char.ToLowerInvariant(c));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    public string Denormalize(string propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
            return propertyName;

        var parts = propertyName.Split('_', StringSplitOptions.RemoveEmptyEntries);
        var sb = new StringBuilder(propertyName.Length);
        foreach (var part in parts)
        {
            sb.Append(char.ToUpperInvariant(part[0]));
            if (part.Length > 1)
                sb.Append(part[1..]);
        }

        return sb.ToString();
    }
}