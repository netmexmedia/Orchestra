using System.Collections.Immutable;

namespace Orchestra.Component.HttpFoundation;

public class RequestStack
{
    private readonly AsyncLocal<ImmutableStack<Request>?> _stack = new();

    public Request? CurrentRequest
    {
        get
        {
            var current = _stack.Value;
            return current is null || current.IsEmpty ? null : current.Peek();
        }
    }

    public Request? MainRequest
    {
        get
        {
            var current = _stack.Value;
            if (current is null || current.IsEmpty)
                return null;

            Request? bottom = null;
            foreach (var req in current)
                bottom = req;

            return bottom;
        }
    }

    public Request? ParentRequest
    {
        get
        {
            var current = _stack.Value;
            if (current is null || current.IsEmpty)
                return null;

            var popped = current.Pop();
            return popped.IsEmpty ? null : popped.Peek();
        }
    }

    public int Count
    {
        get
        {
            var current = _stack.Value;
            return current is null || current.IsEmpty ? 0 : current.Count();
        }
    }

    public void Push(Request request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var current = _stack.Value ?? ImmutableStack<Request>.Empty;
        _stack.Value = current.Push(request);
    }

    public Request? Pop()
    {
        var current = _stack.Value;
        if (current is null || current.IsEmpty)
            return null;

        _stack.Value = current.Pop(out var popped);
        return popped;
    }

    public void Clear() => _stack.Value = ImmutableStack<Request>.Empty;
}