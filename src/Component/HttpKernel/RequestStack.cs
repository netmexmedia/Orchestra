using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel;

public sealed class RequestStack
{
    private static readonly AsyncLocal<List<Request>?> CurrentStack = new();

    private static List<Request> Stack => CurrentStack.Value ??= [];

    public Request? CurrentRequest => Stack.Count > 0 ? Stack[^1] : null;

    public Request? MainRequest => Stack.Count > 0 ? Stack[0] : null;

    public Request? ParentRequest => Stack.Count > 1 ? Stack[^2] : null;

    public int Count => Stack.Count;

    public void Push(Request request) => Stack.Add(request);

    public Request? Pop()
    {
        if (Stack.Count == 0)
            return null;

        var last = Stack[^1];
        Stack.RemoveAt(Stack.Count - 1);
        return last;
    }
}