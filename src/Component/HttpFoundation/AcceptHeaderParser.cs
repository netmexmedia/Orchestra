using System.Globalization;

namespace Orchestra.Component.HttpFoundation;

public static class AcceptHeaderParser
{
    public static IReadOnlyList<AcceptHeaderItem> Parse(string? acceptHeader)
    {
        if (string.IsNullOrWhiteSpace(acceptHeader))
            return [];

        var items = new List<AcceptHeaderItem>();
        var segments = acceptHeader.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        for (var index = 0; index < segments.Length; index++)
        {
            var parts = segments[index].Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 0)
                continue;

            var mediaType = parts[0].ToLowerInvariant();
            var quality = 1.0;
            var parameters = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            for (var i = 1; i < parts.Length; i++)
            {
                var eqIdx = parts[i].IndexOf('=');
                if (eqIdx <= 0)
                    continue;

                var key = parts[i][..eqIdx].Trim();
                var value = parts[i][(eqIdx + 1)..].Trim().Trim('"');

                if (key.Equals("q", StringComparison.OrdinalIgnoreCase))
                {
                    if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedQ))
                    {
                        quality = Math.Clamp(parsedQ, 0.0, 1.0);
                    }
                }
                else
                {
                    parameters[key] = value;
                }
            }

            if (quality > 0.0)
            {
                items.Add(new AcceptHeaderItem(mediaType, quality, parameters));
            }
        }

        return items
            .OrderByDescending(i => i.Quality)
            .ThenByDescending(i => i.Specificity)
            .ToList();
    }
}