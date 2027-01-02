using System.Collections;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Orchestra.Component.Serializer.Mapping;
using Orchestra.Component.Serializer.NameConverter;
using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Serializer.Attribute;
using Orchestra.Contracts.Serializer.Exception;

namespace Orchestra.Component.Serializer.Normalizer;

public sealed class ObjectNormalizer : AbstractNormalizer
{
    private readonly IClassMetadataFactory _metadataFactory;
    private readonly INameConverter _innerNameConverter;

    public ObjectNormalizer(
        IClassMetadataFactory? metadataFactory = null,
        INameConverter? nameConverter = null,
        SerializationContext? defaultContext = null)
        : base(defaultContext)
    {
        _metadataFactory = metadataFactory ?? new ClassMetadataFactory();
        _innerNameConverter = nameConverter ?? new CamelCaseNameConverter();
    }

    public override IReadOnlyDictionary<Type, bool> GetSupportedTypes(string? format) =>
        new Dictionary<Type, bool> { [typeof(object)] = false };

    public override bool SupportsNormalization(object? data, string? format = null, SerializationContext? context = null)
    {
        if (data is null)
            return false;

        var type = data.GetType();
        return !IsScalarOrBuiltIn(type) && data is not IEnumerable;
    }

    public override bool SupportsDenormalization(object? data, Type type, string? format = null, SerializationContext? context = null)
    {
        if (IsScalarOrBuiltIn(type) || type.IsArray)
            return false;

        if (typeof(IEnumerable).IsAssignableFrom(type) && type != typeof(string))
            return false;

        return !type.IsPrimitive && !type.IsEnum;
    }

    public override object? Normalize(object? data, string? format = null, SerializationContext? context = null)
    {
        if (data is null)
            return null;

        var type = data.GetType();
        var metadata = _metadataFactory.GetMetadataFor(type);
        var effectiveContext = ApplyClassContext(MergeContext(context), metadata.ClassContextAttributes);

        var refCounts = effectiveContext.CircularReferenceCounts;
        var limit = effectiveContext.CircularReferenceLimit;

        refCounts.TryGetValue(data, out var currentCount);
        if (currentCount >= limit)
        {
            if (effectiveContext.CircularReferenceHandler is not null)
                return effectiveContext.CircularReferenceHandler(data, format, effectiveContext);

            throw new CircularReferenceException(
                $"A circular reference has been detected when serializing the object of class \"{type.FullName}\" (configured limit: {limit}).");
        }

        refCounts[data] = currentCount + 1;

        try
        {
            var activeGroups = effectiveContext.Groups;
            var ignoredAttributes = effectiveContext.IgnoredAttributes;
            var result = new Dictionary<string, object?>(StringComparer.Ordinal);

            var discriminator = ResolveDiscriminatorForType(type);
            if (discriminator is not null)
                result[discriminator.Value.TypeProperty] = discriminator.Value.TypeValue;

            foreach (var attrMeta in metadata.AttributesMetadata.Values)
            {
                if (attrMeta.IsIgnored || !attrMeta.CanRead)
                    continue;

                if (ignoredAttributes is not null && ignoredAttributes.Contains(attrMeta.Name))
                    continue;

                if (!IsAllowedByGroups(attrMeta, activeGroups))
                    continue;

                var serializedKey = attrMeta.SerializedName ?? _innerNameConverter.Normalize(attrMeta.Name);

                if (effectiveContext.EnableMaxDepth && attrMeta.MaxDepth is { } maxDepth)
                {
                    var currentDepth = effectiveContext.AttributeDepths.GetValueOrDefault(attrMeta.Name, 0);
                    if (currentDepth >= maxDepth)
                    {
                        if (effectiveContext.MaxDepthHandler is not null)
                        {
                            var rawVal = attrMeta.GetValue(data);
                            WriteNormalizedAttribute(result, attrMeta, serializedKey,
                                effectiveContext.MaxDepthHandler(rawVal, data, attrMeta.Name, format, effectiveContext));
                        }
                        continue;
                    }
                }

                var value = attrMeta.GetValue(data);
                if (value is null && effectiveContext.SkipNullValues)
                    continue;

                var childContext = BuildChildContext(effectiveContext, attrMeta);
                var normalizedValue = value is null
                    ? null
                    : (Normalizer ?? this).Normalize(value, format, childContext);

                if (normalizedValue is null && effectiveContext.SkipNullValues)
                    continue;

                WriteNormalizedAttribute(result, attrMeta, serializedKey, normalizedValue);
            }

            return result;
        }
        finally
        {
            if (currentCount == 0)
                refCounts.Remove(data);
            else
                refCounts[data] = currentCount;
        }
    }

    public override object? Denormalize(object? data, Type type, string? format = null, SerializationContext? context = null)
    {
        if (data is null)
            return null;

        var baseContext = MergeContext(context);

        if (data is not IDictionary<string, object?> dict)
        {
            if (data is IDictionary nonGenericDict)
            {
                dict = new Dictionary<string, object?>(StringComparer.Ordinal);
                foreach (DictionaryEntry entry in nonGenericDict)
                {
                    if (entry.Key is not null)
                        dict[entry.Key.ToString()!] = entry.Value;
                }
            }
            else
            {
                throw NotNormalizableValueException.CreateForUnexpectedDataType(
                    $"Expected an object map to denormalize into \"{type.FullName}\", got \"{data.GetType().FullName}\".",
                    data,
                    [type.FullName ?? type.Name]);
            }
        }

        var targetType = ResolveConcreteTargetType(type, dict);
        var metadata = _metadataFactory.GetMetadataFor(targetType);
        var effectiveContext = ApplyClassContext(baseContext, metadata.ClassContextAttributes);
        var activeGroups = effectiveContext.Groups;
        var ignoredAttributes = effectiveContext.IgnoredAttributes;

        var incomingByAttr = new Dictionary<string, (AttributeMetadata Meta, object? RawValue)>(StringComparer.OrdinalIgnoreCase);
        var extraAttributes = new List<string>();
        var consumedRootKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var discriminatorProp = targetType.GetCustomAttribute<DiscriminatorMapAttribute>(inherit: true)?.TypeProperty
                                ?? type.GetCustomAttribute<DiscriminatorMapAttribute>(inherit: true)?.TypeProperty;

        // First extract [SerializedPath] attributes from nested dictionary paths
        foreach (var attrMeta in metadata.AttributesMetadata.Values)
        {
            if (attrMeta.ParsedPathSegments.Count == 0)
                continue;

            if (TryExtractPathValue(dict, attrMeta.ParsedPathSegments, out var pathVal))
            {
                consumedRootKeys.Add(attrMeta.ParsedPathSegments[0]);

                if (attrMeta.IsIgnored || (ignoredAttributes is not null && ignoredAttributes.Contains(attrMeta.Name)))
                    continue;

                if (!IsAllowedByGroups(attrMeta, activeGroups))
                    continue;

                incomingByAttr[attrMeta.Name] = (attrMeta, pathVal);
            }
        }

        foreach (var (rawKey, rawValue) in dict)
        {
            if (consumedRootKeys.Contains(rawKey))
                continue;

            if (discriminatorProp is not null && string.Equals(rawKey, discriminatorProp, StringComparison.Ordinal))
                continue;

            var attrMeta = metadata.AttributesMetadata.Values.FirstOrDefault(a =>
                a.ParsedPathSegments.Count == 0 &&
                string.Equals(a.SerializedName, rawKey, StringComparison.OrdinalIgnoreCase));

            if (attrMeta is null)
            {
                var logicalName = _innerNameConverter.Denormalize(rawKey);
                if (!metadata.AttributesMetadata.TryGetValue(logicalName, out attrMeta) || attrMeta.ParsedPathSegments.Count > 0)
                {
                    attrMeta = metadata.AttributesMetadata.Values.FirstOrDefault(a =>
                        a.ParsedPathSegments.Count == 0 &&
                        string.Equals(a.Name, logicalName, StringComparison.OrdinalIgnoreCase));
                }
            }

            if (attrMeta is null)
            {
                extraAttributes.Add(rawKey);
                continue;
            }

            if (attrMeta.IsIgnored || (ignoredAttributes is not null && ignoredAttributes.Contains(attrMeta.Name)))
                continue;

            if (!IsAllowedByGroups(attrMeta, activeGroups))
                continue;

            incomingByAttr[attrMeta.Name] = (attrMeta, rawValue);
        }

        if (!effectiveContext.AllowExtraAttributes && extraAttributes.Count > 0)
            throw new ExtraAttributesException(extraAttributes);

        var partialErrors = effectiveContext.CollectDenormalizationErrors ? new List<NotNormalizableValueException>() : null;
        var instance = InstantiateObject(targetType, incomingByAttr, format, effectiveContext, partialErrors, out var usedInConstructor);

        var denormalizer = Denormalizer ?? this;

        foreach (var (attrName, (attrMeta, rawValue)) in incomingByAttr)
        {
            if (usedInConstructor.Contains(attrName))
                continue;

            if (!attrMeta.CanWrite)
                continue;

            var childContext = BuildChildContext(effectiveContext, attrMeta);

            try
            {
                var convertedValue = DenormalizeMemberValue(denormalizer, rawValue, attrMeta.MemberType, attrName, format, childContext);
                attrMeta.SetValue(instance, convertedValue);
            }
            catch (NotNormalizableValueException ex) when (partialErrors is not null)
            {
                partialErrors.Add(ex);
            }
        }

        if (partialErrors is { Count: > 0 })
            throw new PartialDenormalizationException(instance, partialErrors);

        return instance;
    }

    private static void WriteNormalizedAttribute(
        Dictionary<string, object?> root,
        AttributeMetadata attrMeta,
        string fallbackKey,
        object? value)
    {
        if (attrMeta.ParsedPathSegments.Count == 0)
        {
            root[fallbackKey] = value;
            return;
        }

        var current = root;
        for (int i = 0; i < attrMeta.ParsedPathSegments.Count - 1; i++)
        {
            var segment = attrMeta.ParsedPathSegments[i];
            if (!current.TryGetValue(segment, out var existing) || existing is not Dictionary<string, object?> nextDict)
            {
                nextDict = new Dictionary<string, object?>(StringComparer.Ordinal);
                current[segment] = nextDict;
            }
            current = nextDict;
        }

        current[attrMeta.ParsedPathSegments[^1]] = value;
    }

    private static bool TryExtractPathValue(
        IDictionary<string, object?> root,
        IReadOnlyList<string> segments,
        out object? value)
    {
        object? current = root;
        foreach (var segment in segments)
        {
            if (current is IDictionary<string, object?> typedDict)
            {
                if (!typedDict.TryGetValue(segment, out current))
                {
                    value = null;
                    return false;
                }
            }
            else if (current is IDictionary nonGenericDict)
            {
                if (!nonGenericDict.Contains(segment))
                {
                    value = null;
                    return false;
                }
                current = nonGenericDict[segment];
            }
            else
            {
                value = null;
                return false;
            }
        }

        value = current;
        return true;
    }

    private object InstantiateObject(
        Type targetType,
        Dictionary<string, (AttributeMetadata Meta, object? RawValue)> incomingByAttr,
        string? format,
        SerializationContext context,
        List<NotNormalizableValueException>? partialErrors,
        out HashSet<string> usedAttributes)
    {
        usedAttributes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (targetType.IsAbstract || targetType.IsInterface)
        {
            throw new NotNormalizableValueException(
                $"Cannot instantiate abstract type or interface \"{targetType.FullName}\" without a matching [DiscriminatorMap] entry.");
        }

        var constructors = targetType
            .GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .OrderByDescending(c => c.GetParameters().Length)
            .ToArray();

        if (constructors.Length == 0)
        {
            if (targetType.IsValueType)
                return Activator.CreateInstance(targetType)!;

            throw new NotNormalizableValueException($"No public constructor found for \"{targetType.FullName}\".");
        }

        var denormalizer = Denormalizer ?? this;
        var typeName = targetType.FullName ?? targetType.Name;
        IReadOnlyDictionary<string, object?>? contextDefaults = null;
        context.DefaultConstructorArguments?.TryGetValue(targetType, out contextDefaults);

        foreach (var ctor in constructors)
        {
            var parameters = ctor.GetParameters();
            var args = new object?[parameters.Length];
            var matched = new List<string>();
            var missingRequired = new List<string>();

            for (int i = 0; i < parameters.Length; i++)
            {
                var param = parameters[i];
                var paramName = param.Name ?? $"arg{i}";

                if (incomingByAttr.TryGetValue(paramName, out var entry))
                {
                    var childContext = BuildChildContext(context, entry.Meta);
                    try
                    {
                        args[i] = DenormalizeMemberValue(denormalizer, entry.RawValue, param.ParameterType, paramName, format, childContext);
                        matched.Add(entry.Meta.Name);
                    }
                    catch (NotNormalizableValueException ex) when (partialErrors is not null)
                    {
                        partialErrors.Add(ex);
                        args[i] = param.HasDefaultValue
                            ? param.DefaultValue
                            : (param.ParameterType.IsValueType ? Activator.CreateInstance(param.ParameterType) : null);
                        matched.Add(entry.Meta.Name);
                    }
                }
                else if (contextDefaults is not null && contextDefaults.TryGetValue(paramName, out var ctxArg))
                {
                    args[i] = ctxArg;
                }
                else if (param.HasDefaultValue)
                {
                    args[i] = param.DefaultValue;
                }
                else
                {
                    missingRequired.Add(paramName);
                }
            }

            if (missingRequired.Count == 0)
            {
                foreach (var name in matched)
                    usedAttributes.Add(name);

                try
                {
                    return ctor.Invoke(args);
                }
                catch (TargetInvocationException tie) when (tie.InnerException is not null)
                {
                    ExceptionDispatchInfo.Capture(tie.InnerException).Throw();
                }
            }

            if (constructors.Length == 1)
            {
                throw new MissingConstructorArgumentsException(
                    $"Cannot create an instance of \"{typeName}\" from serialized data because its constructor requires the following parameters to be present: {string.Join(", ", missingRequired)}.",
                    targetType,
                    missingRequired);
            }
        }

        var parameterless = constructors.FirstOrDefault(c => c.GetParameters().Length == 0);
        if (parameterless is not null)
            return parameterless.Invoke(null);

        var primaryParams = constructors[0].GetParameters()
            .Where(p => !p.HasDefaultValue && !incomingByAttr.ContainsKey(p.Name ?? string.Empty))
            .Select(p => p.Name ?? "unknown")
            .ToList();

        throw new MissingConstructorArgumentsException(
            $"Cannot create an instance of \"{typeName}\" from serialized data because its constructor requires the following parameters to be present: {string.Join(", ", primaryParams)}.",
            targetType,
            primaryParams);
    }

    private static object? DenormalizeMemberValue(
        IDenormalizer denormalizer,
        object? rawValue,
        Type targetType,
        string path,
        string? format,
        SerializationContext context)
    {
        var underlying = Nullable.GetUnderlyingType(targetType);

        // Treat empty strings from CSV/XML cells as null for nullable value types
        if (rawValue is null || (rawValue is string emptyStr && string.IsNullOrWhiteSpace(emptyStr) && underlying is not null))
        {
            if (!targetType.IsValueType || underlying is not null)
                return null;

            if (context.DisableTypeEnforcement)
                return Activator.CreateInstance(targetType);

            throw NotNormalizableValueException.CreateForUnexpectedDataType(
                $"Expected non-null value of type \"{targetType.FullName}\" for attribute \"{path}\", got null.",
                null,
                [targetType.FullName ?? targetType.Name],
                path);
        }

        var nonNullTargetType = underlying ?? targetType;

        if (nonNullTargetType.IsInstanceOfType(rawValue))
            return rawValue;

        if (denormalizer.SupportsDenormalization(rawValue, nonNullTargetType, format, context))
        {
            try
            {
                return denormalizer.Denormalize(rawValue, nonNullTargetType, format, context);
            }
            catch (NotNormalizableValueException ex) when (ex.Path is null)
            {
                throw new NotNormalizableValueException(ex.Message, path, ex.ExpectedTypes, ex.CurrentType, ex.InnerException);
            }
        }

        try
        {
            return ScalarTypeConverter.ConvertToTarget(rawValue, nonNullTargetType, path);
        }
        catch (System.Exception ex) when (ex is not ISerializerException)
        {
            throw NotNormalizableValueException.CreateForUnexpectedDataType(
                $"Failed to denormalize attribute \"{path}\" into \"{nonNullTargetType.FullName}\": {ex.Message}",
                rawValue,
                [nonNullTargetType.FullName ?? nonNullTargetType.Name],
                path,
                ex);
        }
    }

    private static object? ConvertPrimitive(object rawValue, Type targetType, string path)
    {
        if (targetType == typeof(string))
            return Convert.ToString(rawValue, System.Globalization.CultureInfo.InvariantCulture);

        if (targetType == typeof(bool))
        {
            if (rawValue is bool b) return b;
            if (rawValue is string s)
            {
                if (bool.TryParse(s, out var parsedBool)) return parsedBool;
                if (s == "1") return true;
                if (s == "0") return false;
            }
            if (rawValue is IConvertible c)
                return c.ToBoolean(System.Globalization.CultureInfo.InvariantCulture);
        }

        if (targetType == typeof(int))
            return Convert.ToInt32(rawValue, System.Globalization.CultureInfo.InvariantCulture);
        if (targetType == typeof(long))
            return Convert.ToInt64(rawValue, System.Globalization.CultureInfo.InvariantCulture);
        if (targetType == typeof(short))
            return Convert.ToInt16(rawValue, System.Globalization.CultureInfo.InvariantCulture);
        if (targetType == typeof(byte))
            return Convert.ToByte(rawValue, System.Globalization.CultureInfo.InvariantCulture);
        if (targetType == typeof(uint))
            return Convert.ToUInt32(rawValue, System.Globalization.CultureInfo.InvariantCulture);
        if (targetType == typeof(ulong))
            return Convert.ToUInt64(rawValue, System.Globalization.CultureInfo.InvariantCulture);
        if (targetType == typeof(ushort))
            return Convert.ToUInt16(rawValue, System.Globalization.CultureInfo.InvariantCulture);
        if (targetType == typeof(sbyte))
            return Convert.ToSByte(rawValue, System.Globalization.CultureInfo.InvariantCulture);
        if (targetType == typeof(double))
            return Convert.ToDouble(rawValue, System.Globalization.CultureInfo.InvariantCulture);
        if (targetType == typeof(float))
            return Convert.ToSingle(rawValue, System.Globalization.CultureInfo.InvariantCulture);
        if (targetType == typeof(decimal))
            return Convert.ToDecimal(rawValue, System.Globalization.CultureInfo.InvariantCulture);
        if (targetType == typeof(char))
            return Convert.ToChar(rawValue, System.Globalization.CultureInfo.InvariantCulture);

        throw NotNormalizableValueException.CreateForUnexpectedDataType(
            $"Cannot convert value of type \"{rawValue.GetType().FullName}\" to \"{targetType.FullName}\" at \"{path}\".",
            rawValue,
            [targetType.FullName ?? targetType.Name],
            path);
    }

    private static SerializationContext ApplyClassContext(SerializationContext context, IReadOnlyList<ContextAttribute> classContextAttributes)
    {
        if (classContextAttributes.Count == 0)
            return context;

        var activeGroups = context.Groups;
        var updated = new SerializationContext(context);

        foreach (var ctxAttr in classContextAttributes)
        {
            if (ctxAttr.Groups.Count == 0 ||
                (activeGroups is { Count: > 0 } &&
                 ctxAttr.Groups.Any(g => activeGroups.Contains(g, StringComparer.OrdinalIgnoreCase))))
            {
                updated.Set(ctxAttr.Key, ctxAttr.Value);
            }
        }

        return updated;
    }

    private static SerializationContext BuildChildContext(SerializationContext parent, AttributeMetadata attrMeta)
    {
        var child = parent.CloneForChild(attrMeta.Name);

        if (attrMeta.ContextAttributes is { Count: > 0 })
        {
            var activeGroups = parent.Groups;
            foreach (var ctxAttr in attrMeta.ContextAttributes)
            {
                if (ctxAttr.Groups.Count == 0 ||
                    (activeGroups is { Count: > 0 } &&
                     ctxAttr.Groups.Any(g => activeGroups.Contains(g, StringComparer.OrdinalIgnoreCase))))
                {
                    child.Set(ctxAttr.Key, ctxAttr.Value);
                }
            }
        }

        return child;
    }

    private static bool IsAllowedByGroups(AttributeMetadata attrMeta, IReadOnlyCollection<string>? activeGroups)
    {
        if (activeGroups is null || activeGroups.Count == 0)
            return true;

        if (attrMeta.Groups.Count == 0)
            return false;

        foreach (var attrGroup in attrMeta.Groups)
        {
            foreach (var activeGroup in activeGroups)
            {
                if (string.Equals(attrGroup, activeGroup, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }

        return false;
    }

    private static (string TypeProperty, string TypeValue)? ResolveDiscriminatorForType(Type concreteType)
    {
        var candidates = new List<Type>();
        if (concreteType.BaseType is not null)
            candidates.Add(concreteType.BaseType);
        candidates.AddRange(concreteType.GetInterfaces());
        candidates.Add(concreteType);

        foreach (var candidate in candidates)
        {
            var map = candidate.GetCustomAttribute<DiscriminatorMapAttribute>(inherit: true);
            if (map is null)
                continue;

            foreach (var (discriminatorValue, mappedType) in map.Mapping)
            {
                if (mappedType == concreteType)
                    return (map.TypeProperty, discriminatorValue);
            }
        }

        return null;
    }

    private static Type ResolveConcreteTargetType(Type declaredType, IDictionary<string, object?> data)
    {
        var map = declaredType.GetCustomAttribute<DiscriminatorMapAttribute>(inherit: true);
        if (map is null)
            return declaredType;

        if (!data.TryGetValue(map.TypeProperty, out var rawDiscriminator) || rawDiscriminator is null)
        {
            if (!declaredType.IsAbstract && !declaredType.IsInterface)
                return declaredType;

            throw new NotNormalizableValueException(
                $"Missing type discriminator property \"{map.TypeProperty}\" required to denormalize \"{declaredType.FullName}\".");
        }

        var discriminatorValue = rawDiscriminator.ToString()!;
        if (!map.Mapping.TryGetValue(discriminatorValue, out var resolvedType))
        {
            throw new NotNormalizableValueException(
                $"Unknown discriminator value \"{discriminatorValue}\" for property \"{map.TypeProperty}\" on \"{declaredType.FullName}\". Allowed values: {string.Join(", ", map.Mapping.Keys)}.");
        }

        return resolvedType;
    }

    private static bool IsScalarOrBuiltIn(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type) ?? type;
        return underlying.IsPrimitive ||
               underlying.IsEnum ||
               underlying == typeof(string) ||
               underlying == typeof(decimal) ||
               underlying == typeof(DateTime) ||
               underlying == typeof(DateTimeOffset) ||
               underlying == typeof(DateOnly) ||
               underlying == typeof(TimeOnly) ||
               underlying == typeof(TimeSpan) ||
               underlying == typeof(Guid) ||
               underlying == typeof(Uri) ||
               underlying == typeof(Version) ||
               underlying == typeof(byte[]) ||
               underlying == typeof(System.Numerics.BigInteger) ||
               underlying == typeof(Int128) ||
               underlying == typeof(UInt128) ||
               underlying == typeof(Half);
    }
}
