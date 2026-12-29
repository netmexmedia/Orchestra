namespace Orchestra.Component.ExpressionLanguage;

public static class ExpressionOperators
{
    public const string TrueLiteral = "true";
    public const string FalseLiteral = "false";
    public const string NullLiteral = "null";

    public const string NotWordPrefix = "not ";
    public const char NotSymbolPrefix = '!';
    public const string ArgumentSeparator = ",";

    public static readonly string[] OrOperators = [" or ", " || "];
    public static readonly string[] AndOperators = [" and ", " && "];
    public static readonly string[] ComparisonOperators = ["===", "!==", "==", "!=", ">=", "<=", ">", "<"];
}