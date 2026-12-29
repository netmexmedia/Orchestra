using System.Globalization;

namespace Orchestra.Component.Validator.Constraints;

internal static class ComparisonHelper
{
    public static bool AreEqual(object? left, object? right)
    {
        if (ReferenceEquals(left, right))
            return true;

        if (left is null || right is null)
            return false;

        if (TryConvertToDecimal(left, out var dLeft) && TryConvertToDecimal(right, out var dRight))
            return dLeft == dRight;

        return Equals(left, right);
    }

    public static bool TryCompare(object left, object? right, out int comparison)
    {
        comparison = 0;
        if (right is null)
            return false;

        if (TryConvertToDecimal(left, out var dLeft) && TryConvertToDecimal(right, out var dRight))
        {
            comparison = dLeft.CompareTo(dRight);
            return true;
        }

        if (left.GetType() == right.GetType() && left is IComparable comparable)
        {
            comparison = comparable.CompareTo(right);
            return true;
        }

        return false;
    }

    private static bool TryConvertToDecimal(object value, out decimal result)
    {
        switch (value)
        {
            case byte or sbyte or short or ushort or int or uint or long or ulong or decimal:
                result = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                return true;
            case float f when !float.IsNaN(f) && !float.IsInfinity(f):
                result = Convert.ToDecimal(f, CultureInfo.InvariantCulture);
                return true;
            case double d when !double.IsNaN(d) && !double.IsInfinity(d):
                result = Convert.ToDecimal(d, CultureInfo.InvariantCulture);
                return true;
            default:
                result = 0;
                return false;
        }
    }
}