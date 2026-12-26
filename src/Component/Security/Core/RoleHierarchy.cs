namespace Orchestra.Component.Security.Core;

public sealed class RoleHierarchy(IReadOnlyDictionary<string, IReadOnlyList<string>> map)
{
    public IReadOnlySet<string> GetReachableRoles(IEnumerable<string> roles)
    {
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var queue = new Queue<string>(roles);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (!visited.Add(current))
                continue;

            if (map.TryGetValue(current, out var children))
            {
                foreach (var child in children)
                    queue.Enqueue(child);
            }
        }

        return visited;
    }
}