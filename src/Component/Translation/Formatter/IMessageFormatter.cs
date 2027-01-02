namespace Orchestra.Component.Translation.Formatter;

public interface IMessageFormatter
{
    string Format(string message, string locale, IDictionary<string, object?>? parameters = null);
}