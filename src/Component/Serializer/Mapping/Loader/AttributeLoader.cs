using System.Reflection;
using Orchestra.Contracts.Serializer.Attribute;

namespace Orchestra.Component.Serializer.Mapping.Loader;

public sealed class AttributeLoader : IMappingLoader
{
    public ClassMetadata LoadClassMetadata(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        var classGroups = type.GetCustomAttributes<GroupsAttribute>(inherit: true)
            .SelectMany(g => g.Groups)
            .ToArray();

        var classContext = type.GetCustomAttributes<ContextAttribute>(inherit: true).ToArray();
        var discriminator = type.GetCustomAttribute<DiscriminatorMapAttribute>(inherit: true);

        var members = new Dictionary<string, AttributeMetadata>(StringComparer.Ordinal);

        foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (prop.GetIndexParameters().Length > 0)
                continue;

            var meta = new AttributeMetadata(prop.Name, prop.PropertyType, property: prop)
            {
                IsIgnored = prop.IsDefined(typeof(IgnoreAttribute), inherit: true),
                SerializedName = prop.GetCustomAttribute<SerializedNameAttribute>(inherit: true)?.SerializedName,
                MaxDepth = prop.GetCustomAttribute<MaxDepthAttribute>(inherit: true)?.MaxDepth,
                ContextAttributes = prop.GetCustomAttributes<ContextAttribute>(inherit: true).ToArray()
            };
            meta.SetSerializedPath(prop.GetCustomAttribute<SerializedPathAttribute>(inherit: true)?.SerializedPath);

            meta.AddGroups(classGroups);
            foreach (var groupAttr in prop.GetCustomAttributes<GroupsAttribute>(inherit: true))
                meta.AddGroups(groupAttr.Groups);

            members[prop.Name] = meta;
        }

        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
        {
            if (method.IsSpecialName || method.GetParameters().Length > 0 || method.ReturnType == typeof(void))
                continue;

            if (method.DeclaringType == typeof(object))
                continue;

            if (!TryExtractGetterName(method.Name, out var logicalName))
                continue;

            if (members.ContainsKey(logicalName))
                continue;

            var hasSerializerAttr =
                method.IsDefined(typeof(GroupsAttribute), inherit: true) ||
                method.IsDefined(typeof(SerializedNameAttribute), inherit: true) ||
                method.IsDefined(typeof(SerializedPathAttribute), inherit: true) ||
                method.IsDefined(typeof(MaxDepthAttribute), inherit: true) ||
                method.IsDefined(typeof(ContextAttribute), inherit: true);

            if (!hasSerializerAttr || method.IsDefined(typeof(IgnoreAttribute), inherit: true))
                continue;

            var meta = new AttributeMetadata(logicalName, method.ReturnType, getterMethod: method)
            {
                SerializedName = method.GetCustomAttribute<SerializedNameAttribute>(inherit: true)?.SerializedName,
                MaxDepth = method.GetCustomAttribute<MaxDepthAttribute>(inherit: true)?.MaxDepth,
                ContextAttributes = method.GetCustomAttributes<ContextAttribute>(inherit: true).ToArray()
            };
            meta.SetSerializedPath(method.GetCustomAttribute<SerializedPathAttribute>(inherit: true)?.SerializedPath);

            meta.AddGroups(classGroups);
            foreach (var groupAttr in method.GetCustomAttributes<GroupsAttribute>(inherit: true))
                meta.AddGroups(groupAttr.Groups);

            members[logicalName] = meta;
        }

        return new ClassMetadata(type, members, discriminator, classContext);
    }

    private static bool TryExtractGetterName(string methodName, out string logicalName)
    {
        if (methodName.StartsWith("Get", StringComparison.Ordinal) && methodName.Length > 3)
        {
            logicalName = methodName[3..];
            return true;
        }
        if (methodName.StartsWith("Is", StringComparison.Ordinal) && methodName.Length > 2)
        {
            logicalName = methodName[2..];
            return true;
        }
        if (methodName.StartsWith("Has", StringComparison.Ordinal) && methodName.Length > 3)
        {
            logicalName = methodName[3..];
            return true;
        }

        logicalName = string.Empty;
        return false;
    }
}
