using System.Collections;
using System.Globalization;
using System.Reflection;
using Orchestra.Component.ExpressionLanguage.Exception;

namespace Orchestra.Component.ExpressionLanguage;

internal static class ExpressionRuntime
{
    public static bool ToBoolean(object? value)
    {
        return value switch
        {
            null => false,
            bool b => b,
            string s => s.Length > 0,
            decimal d => d != 0m,
            int i => i != 0,
            long l => l != 0,
            double db => db != 0.0 && !double.IsNaN(db),
            float f => f != 0f && !float.IsNaN(f),
            byte b => b != 0,
            sbyte sb => sb != 0,
            short s => s != 0,
            ushort us => us != 0,
            uint ui => ui != 0,
            ulong ul => ul != 0,
            ICollection col => col.Count > 0,
            IEnumerable enumerable => HasAnyElement(enumerable),
            _ => true
        };
    }

    private static bool HasAnyElement(IEnumerable enumerable)
    {
        var enumerator = enumerable.GetEnumerator();
        try
        {
            return enumerator.MoveNext();
        }
        finally
        {
            (enumerator as IDisposable)?.Dispose();
        }
    }

    public static bool TryToDecimal(object? value, out decimal result)
    {
        switch (value)
        {
            case decimal d:
                result = d;
                return true;
            case int i:
                result = i;
                return true;
            case long l:
                result = l;
                return true;
            case short s:
                result = s;
                return true;
            case byte b:
                result = b;
                return true;
            case sbyte sb:
                result = sb;
                return true;
            case ushort us:
                result = us;
                return true;
            case uint ui:
                result = ui;
                return true;
            case ulong ul:
                result = ul;
                return true;
            case double db when !double.IsNaN(db) && !double.IsInfinity(db):
                result = Convert.ToDecimal(db, CultureInfo.InvariantCulture);
                return true;
            case float f when !float.IsNaN(f) && !float.IsInfinity(f):
                result = Convert.ToDecimal(f, CultureInfo.InvariantCulture);
                return true;
            default:
                result = 0m;
                return false;
        }
    }

    public static decimal ToDecimal(object? value, string? errorMessage = null)
    {
        if (TryToDecimal(value, out var d))
            return d;

        if (value is string s && decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
            return parsed;

        if (value is bool b)
            return b ? 1m : 0m;

        if (value is null)
            return 0m;

        throw new ExpressionLanguageException(errorMessage ?? $"Cannot convert '{value}' ({value.GetType().Name}) to a number.");
    }

    public static bool AreEqual(object? left, object? right)
    {
        if (ReferenceEquals(left, right))
            return true;

        if (left is null || right is null)
            return false;

        if (TryToDecimal(left, out var leftDec) && TryToDecimal(right, out var rightDec))
            return leftDec == rightDec;

        if (left is bool lb && right is bool rb)
            return lb == rb;

        if (left is string ls && right is string rs)
            return string.Equals(ls, rs, StringComparison.Ordinal);

        if (left is Enum le && right is string enumName)
            return string.Equals(le.ToString(), enumName, StringComparison.OrdinalIgnoreCase);

        if (right is Enum re && left is string leftEnumName)
            return string.Equals(re.ToString(), leftEnumName, StringComparison.OrdinalIgnoreCase);

        return Equals(left, right);
    }

    public static bool AreStrictlyEqual(object? left, object? right)
    {
        if (ReferenceEquals(left, right))
            return true;

        if (left is null || right is null)
            return false;

        if (TryToDecimal(left, out var leftDec) && TryToDecimal(right, out var rightDec))
            return leftDec == rightDec;

        if (left.GetType() != right.GetType())
            return false;

        return Equals(left, right);
    }

    public static int Compare(object? left, object? right)
    {
        if (ReferenceEquals(left, right))
            return 0;

        if (left is null)
            return -1;

        if (right is null)
            return 1;

        if (TryToDecimal(left, out var leftDec) && TryToDecimal(right, out var rightDec))
            return decimal.Compare(leftDec, rightDec);

        if (left is string ls && right is string rs)
            return string.Compare(ls, rs, StringComparison.Ordinal);

        if (left is IComparable cmp)
        {
            if (left.GetType() == right.GetType())
                return cmp.CompareTo(right);

            var converted = Convert.ChangeType(right, left.GetType(), CultureInfo.InvariantCulture);
            return cmp.CompareTo(converted);
        }

        throw new ExpressionLanguageException($"Cannot compare '{left.GetType().Name}' and '{right.GetType().Name}'.");
    }

    public static bool ContainsItem(object? collection, object? item)
    {
        if (collection is null)
            return false;

        if (collection is IDictionary dict)
        {
            foreach (DictionaryEntry entry in dict)
            {
                if (AreEqual(entry.Value, item))
                    return true;
            }
            return false;
        }

        if (collection is IEnumerable enumerable and not string)
        {
            foreach (var element in enumerable)
            {
                if (AreEqual(element, item))
                    return true;
            }
            return false;
        }

        return false;
    }

    public static object? GetPropertyOrField(object target, string memberName)
    {
        if (target is IDictionary dict)
        {
            if (dict.Contains(memberName))
                return dict[memberName];

            foreach (DictionaryEntry entry in dict)
            {
                if (entry.Key is string keyStr && string.Equals(keyStr, memberName, StringComparison.OrdinalIgnoreCase))
                    return entry.Value;
            }

            return null;
        }

        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase;
        var type = target.GetType();
        var prop = type.GetProperty(memberName, flags);
        if (prop is not null && prop.GetIndexParameters().Length == 0)
            return prop.GetValue(target);

        var field = type.GetField(memberName, flags);
        if (field is not null)
            return field.GetValue(target);

        throw new ExpressionLanguageException($"Unable to read property or field \"{memberName}\" on type \"{type.Name}\".");
    }

    public static object? GetIndex(object target, object? index)
    {
        if (target is IDictionary dict)
        {
            if (index is not null && dict.Contains(index))
                return dict[index];

            if (index is decimal d && d == Math.Truncate(d))
            {
                var intKey = (int)d;
                if (dict.Contains(intKey))
                    return dict[intKey];
            }

            return null;
        }

        if (target is string str && TryToDecimal(index, out var strIdx))
        {
            var i = (int)strIdx;
            if (i < 0 || i >= str.Length)
                throw new ExpressionLanguageException($"String index {i} is out of range (length {str.Length}).");
            return str[i].ToString();
        }

        if (target is IList list && TryToDecimal(index, out var listIdx))
        {
            var i = (int)listIdx;
            if (i < 0 || i >= list.Count)
                throw new ExpressionLanguageException($"Index {i} is out of range (count {list.Count}).");
            return list[i];
        }

        throw new ExpressionLanguageException($"Cannot index into target of type \"{target.GetType().Name}\" with key \"{index}\".");
    }

    public static object? InvokeMethod(object target, string methodName, object?[] args)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase;
        var type = target.GetType();

        var candidates = type.GetMethods(flags)
            .Where(m => string.Equals(m.Name, methodName, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (candidates.Length == 0)
            throw new ExpressionLanguageException($"Unable to call method \"{methodName}\" on type \"{type.Name}\".");

        foreach (var method in candidates)
        {
            var parameters = method.GetParameters();
            if (TryBindArguments(parameters, args, out var boundArgs))
                return method.Invoke(target, boundArgs);
        }

        throw new ExpressionLanguageException($"No overload of method \"{methodName}\" on type \"{type.Name}\" matches {args.Length} argument(s).");
    }

    private static bool TryBindArguments(ParameterInfo[] parameters, object?[] args, out object?[] boundArgs)
    {
        boundArgs = new object?[parameters.Length];
        if (args.Length > parameters.Length)
            return false;

        for (var i = 0; i < parameters.Length; i++)
        {
            var param = parameters[i];
            if (i >= args.Length)
            {
                if (!param.IsOptional)
                    return false;
                boundArgs[i] = param.DefaultValue;
                continue;
            }

            var arg = args[i];
            if (arg is null)
            {
                if (param.ParameterType.IsValueType && Nullable.GetUnderlyingType(param.ParameterType) is null)
                    return false;
                boundArgs[i] = null;
                continue;
            }

            var targetType = Nullable.GetUnderlyingType(param.ParameterType) ?? param.ParameterType;
            if (targetType.IsInstanceOfType(arg))
            {
                boundArgs[i] = arg;
                continue;
            }

            if (TryToDecimal(arg, out var dec))
            {
                if (targetType == typeof(int)) { boundArgs[i] = (int)dec; continue; }
                if (targetType == typeof(long)) { boundArgs[i] = (long)dec; continue; }
                if (targetType == typeof(double)) { boundArgs[i] = (double)dec; continue; }
                if (targetType == typeof(float)) { boundArgs[i] = (float)dec; continue; }
                if (targetType == typeof(decimal)) { boundArgs[i] = dec; continue; }
                if (targetType == typeof(short)) { boundArgs[i] = (short)dec; continue; }
                if (targetType == typeof(byte)) { boundArgs[i] = (byte)dec; continue; }
            }

            if (targetType.IsEnum && arg is string enumStr && Enum.TryParse(targetType, enumStr, ignoreCase: true, out var enumVal))
            {
                boundArgs[i] = enumVal;
                continue;
            }

            return false;
        }

        return true;
    }
}
