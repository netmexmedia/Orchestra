using System.Globalization;
using System.Numerics;
using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Serializer.Exception;

namespace Orchestra.Component.Serializer.Normalizer;

public sealed class ScalarNormalizer : AbstractNormalizer
{
    public override IReadOnlyDictionary<Type, bool> GetSupportedTypes(string? format) => new Dictionary<Type, bool>
    {
        [typeof(Guid)] = true,
        [typeof(Uri)] = true,
        [typeof(Version)] = true,
        [typeof(byte[])] = true,
        [typeof(BigInteger)] = true,
        [typeof(Int128)] = true,
        [typeof(UInt128)] = true,
        [typeof(Half)] = true
    };

    public override bool SupportsNormalization(object? data, string? format = null, SerializationContext? context = null)
        => data is Guid or Uri or Version or byte[] or BigInteger or Int128 or UInt128 or Half;

    public override object? Normalize(object? data, string? format = null, SerializationContext? context = null) => data switch
    {
        null => null,
        Guid g => g.ToString("D"),
        Uri u => u.OriginalString,
        Version v => v.ToString(),
        byte[] bytes => Convert.ToBase64String(bytes),
        BigInteger bi => bi.ToString(CultureInfo.InvariantCulture),
        Int128 i128 => i128.ToString(CultureInfo.InvariantCulture),
        UInt128 u128 => u128.ToString(CultureInfo.InvariantCulture),
        Half h => (float)h,
        _ => throw new NotNormalizableValueException($"Unsupported scalar type \"{data.GetType().FullName}\".")
    };

    public override bool SupportsDenormalization(object? data, Type type, string? format = null, SerializationContext? context = null)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        return t == typeof(Guid) || t == typeof(Uri) || t == typeof(Version) || t == typeof(byte[]) ||
               t == typeof(BigInteger) || t == typeof(Int128) || t == typeof(UInt128) || t == typeof(Half);
    }

    public override object? Denormalize(object? data, Type type, string? format = null, SerializationContext? context = null)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        if (data is null)
            return Nullable.GetUnderlyingType(type) is not null
                ? null
                : throw new NotNormalizableValueException($"Cannot denormalize null into \"{t.Name}\".");

        if (data.GetType() == t)
            return data;

        try
        {
            if (t == typeof(Guid) && data is string gs)
                return Guid.Parse(gs);

            if (t == typeof(Uri) && data is string us)
                return new Uri(us, UriKind.RelativeOrAbsolute);

            if (t == typeof(Version) && data is string vs)
                return Version.Parse(vs);

            if (t == typeof(byte[]) && data is string b64)
                return Convert.FromBase64String(b64);

            if (t == typeof(BigInteger) || t == typeof(Int128) || t == typeof(UInt128) || t == typeof(Half))
                return ScalarTypeConverter.ConvertToTarget(data, t);
        }
        catch (System.Exception ex) when (ex is not ISerializerException)
        {
            throw new NotNormalizableValueException($"Failed to denormalize value into \"{t.Name}\": {ex.Message}", innerException: ex);
        }

        throw new NotNormalizableValueException($"Cannot denormalize \"{data.GetType().Name}\" into \"{t.Name}\".");
    }
}
