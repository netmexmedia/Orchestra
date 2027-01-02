namespace Orchestra.Component.Finder.Comparator;

public class Comparator
{
    public Comparator(IComparable target, string @operator = "==")
    {
        Target = target ?? throw new ArgumentNullException(nameof(target));
        Operator = @operator switch
        {
            ">" or "<" or ">=" or "<=" or "==" or "!=" => @operator,
            "=" => "==",
            "<>" => "!=",
            _ => throw new ArgumentException($"Invalid comparison operator '{@operator}'.", nameof(@operator))
        };
    }

    public IComparable Target { get; }

    public string Operator { get; }

    public bool Test(IComparable test)
    {
        ArgumentNullException.ThrowIfNull(test);

        var cmp = test.CompareTo(Target);
        return Operator switch
        {
            ">" => cmp > 0,
            ">=" => cmp >= 0,
            "<" => cmp < 0,
            "<=" => cmp <= 0,
            "!=" => cmp != 0,
            _ => cmp == 0
        };
    }
}