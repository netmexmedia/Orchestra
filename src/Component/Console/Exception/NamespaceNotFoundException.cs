namespace Orchestra.Component.Console.Exception;

public class NamespaceNotFoundException : CommandNotFoundException
{
    public NamespaceNotFoundException(string namespaceName, IReadOnlyList<string>? alternatives = null)
        : base(namespaceName, alternatives)
    {
    }
}