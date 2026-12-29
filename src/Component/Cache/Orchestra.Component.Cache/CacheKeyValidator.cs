using Orchestra.Contracts.Cache.Exception;

namespace Orchestra.Component.Cache;

public static class CacheKeyValidator
{
    public const string ReservedCharacters = "{}()/\\@:";
    private static readonly char[] ReservedCharsArray = ReservedCharacters.ToCharArray();

    public static void ValidateKey(string? key)
    {
        if (string.IsNullOrEmpty(key))
        {
            throw new InvalidCacheArgumentException("Cache key must be a non-empty string.");
        }

        if (key.AsSpan().IndexOfAny(ReservedCharsArray) >= 0)
        {
            throw new InvalidCacheArgumentException(
                $"Cache key \"{key}\" contains reserved characters ({ReservedCharacters}).");
        }
    }

    public static void ValidateTag(string? tag)
    {
        if (string.IsNullOrEmpty(tag))
        {
            throw new InvalidCacheArgumentException("Cache tag must be a non-empty string.");
        }

        if (tag.AsSpan().IndexOfAny(ReservedCharsArray) >= 0)
        {
            throw new InvalidCacheArgumentException(
                $"Cache tag \"{tag}\" contains reserved characters ({ReservedCharacters}).");
        }
    }

    public static void ValidateNamespace(string? @namespace)
    {
        if (string.IsNullOrEmpty(@namespace))
        {
            return;
        }

        if (@namespace.AsSpan().IndexOfAny(ReservedCharsArray) >= 0)
        {
            throw new InvalidCacheArgumentException(
                $"Cache namespace \"{@namespace}\" contains reserved characters ({ReservedCharacters}).");
        }
    }
}