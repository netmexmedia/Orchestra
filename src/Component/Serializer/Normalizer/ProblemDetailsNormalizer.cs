using Orchestra.Contracts.Serializer;

namespace Orchestra.Component.Serializer.Normalizer;

public sealed class ProblemDetailsNormalizer : AbstractNormalizer
{
    public override IReadOnlyDictionary<Type, bool> GetSupportedTypes(string? format) =>
        new Dictionary<Type, bool> { [typeof(System.Exception)] = false };

    public override bool SupportsNormalization(object? data, string? format = null, SerializationContext? context = null) =>
        data is System.Exception;

    public override bool SupportsDenormalization(object? data, Type type, string? format = null, SerializationContext? context = null) =>
        false;

    public override object? Normalize(object? data, string? format = null, SerializationContext? context = null)
    {
        if (data is not System.Exception ex)
            return null;

        var effectiveContext = MergeContext(context);
        var result = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["type"] = "https://ietf.org",
            ["title"] = ex.GetType().Name,
            ["detail"] = ex.Message
        };

        if (effectiveContext.Get<bool>("debug", false))
        {
            result["exception"] = ex.GetType().FullName;
            result["stackTrace"] = ex.StackTrace;
        }

        return result;
    }

    public override object? Denormalize(object? data, Type type, string? format = null, SerializationContext? context = null) =>
        throw new NotSupportedException("Denormalizing exceptions is not supported.");
}