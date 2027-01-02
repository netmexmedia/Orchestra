using System.Reflection;
using System.Runtime.ExceptionServices;
using Orchestra.Contracts.Serializer.Attribute;

namespace Orchestra.Component.Serializer.Mapping;

public sealed class AttributeMetadata
{
    private readonly HashSet<string> _groups = new(StringComparer.OrdinalIgnoreCase);

    public AttributeMetadata(
        string name,
        Type memberType,
        PropertyInfo? property = null,
        MethodInfo? getterMethod = null)
    {
        Name = name;
        MemberType = memberType;
        Property = property;
        GetterMethod = getterMethod;
    }

    public string Name { get; }
    public Type MemberType { get; }
    public PropertyInfo? Property { get; }
    public MethodInfo? GetterMethod { get; }

    public IReadOnlySet<string> Groups => _groups;
    public string? SerializedName { get; set; }
    public string? SerializedPath { get; set; }
    public IReadOnlyList<string> ParsedPathSegments { get; private set; } = [];
    public bool IsIgnored { get; set; }
    public int? MaxDepth { get; set; }
    public IReadOnlyList<ContextAttribute> ContextAttributes { get; set; } = [];

    public bool CanRead => Property is { CanRead: true } || GetterMethod is not null;
    public bool CanWrite => Property is { CanWrite: true };

    public void SetSerializedPath(string? serializedPath)
    {
        SerializedPath = serializedPath;
        ParsedPathSegments = ParseSerializedPath(serializedPath);
    }

    public void AddGroups(IEnumerable<string> groups)
    {
        foreach (var group in groups)
        {
            if (!string.IsNullOrWhiteSpace(group))
                _groups.Add(group);
        }
    }

    public object? GetValue(object instance)
    {
        try
        {
            if (Property is not null)
                return Property.GetValue(instance);

            if (GetterMethod is not null)
                return GetterMethod.Invoke(instance, null);

            return null;
        }
        catch (TargetInvocationException tie) when (tie.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(tie.InnerException).Throw();
            return null;
        }
    }

    public void SetValue(object instance, object? value)
    {
        if (Property is null || !Property.CanWrite)
            return;

        try
        {
            Property.SetValue(instance, value);
        }
        catch (TargetInvocationException tie) when (tie.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(tie.InnerException).Throw();
        }
    }

    private static IReadOnlyList<string> ParseSerializedPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return [];

        var segments = new List<string>();
        var span = path.AsSpan().Trim();

        while (!span.IsEmpty)
        {
            if (span[0] == '[')
            {
                var closeIdx = span.IndexOf(']');
                if (closeIdx <= 1)
                    throw new FormatException($"Invalid [SerializedPath] expression \"{path}\".");

                segments.Add(span[1..closeIdx].ToString());
                span = span[(closeIdx + 1)..];
            }
            else
            {
                var nextBracket = span.IndexOf('[');
                if (nextBracket < 0)
                {
                    segments.Add(span.ToString());
                    break;
                }

                segments.Add(span[..nextBracket].ToString());
                span = span[nextBracket..];
            }
        }

        return segments;
    }
}
