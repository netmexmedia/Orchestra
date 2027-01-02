namespace Orchestra.Component.HttpFoundation;

public class ServerBag(IDictionary<string, object?>? parameters = null) : ParameterBag(parameters)
{
    public IDictionary<string, object?> GetHeaders()
    {
        var headers = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in All())
        {
            if (key.StartsWith("HTTP_", StringComparison.OrdinalIgnoreCase))
            {
                var headerName = key[5..].Replace('_', '-');
                headers[headerName] = value;
            }
            else if (key.Equals("CONTENT_TYPE", StringComparison.OrdinalIgnoreCase) ||
                     key.Equals("CONTENT_LENGTH", StringComparison.OrdinalIgnoreCase) ||
                     key.Equals("CONTENT_MD5", StringComparison.OrdinalIgnoreCase))
            {
                headers[key.Replace('_', '-')] = value;
            }
        }
        return headers;
    }
}