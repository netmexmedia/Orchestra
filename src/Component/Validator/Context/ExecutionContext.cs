using System.Runtime.CompilerServices;
using Orchestra.Contracts.Validator;
using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Context;

public sealed class ExecutionContext : IExecutionContext
{
    private readonly ConstraintViolationList _violations = new();
    private readonly HashSet<(object Instance, string Group)> _validatedObjects = new(ReferenceGroupComparer.Instance);

    public ExecutionContext(object? root)
    {
        Root = root;
        Object = root;
        PropertyPath = string.Empty;
        Group = Constraint.DefaultGroup;
    }

    public object? Root { get; }
    public object? Object { get; private set; }
    public string PropertyPath { get; private set; }
    public string Group { get; private set; }
    public object? Value { get; private set; }
    public ConstraintViolationList Violations => _violations;

    public void SetNode(object? value, object? currentObject, string propertyPath)
    {
        Value = value;
        Object = currentObject;
        PropertyPath = propertyPath;
    }

    public void SetGroup(string group) => Group = group;

    public bool MarkObjectValidated(object instance, string group)
        => _validatedObjects.Add((instance, group));

    public IConstraintViolationBuilder BuildViolation(string message, IReadOnlyDictionary<string, object?>? parameters = null)
        => new ConstraintViolationBuilder(this, message, parameters);

    public void AddViolation(string message, IReadOnlyDictionary<string, object?>? parameters = null)
        => BuildViolation(message, parameters).AddViolation();

    private sealed class ConstraintViolationBuilder : IConstraintViolationBuilder
    {
        private readonly ExecutionContext _context;
        private readonly string _messageTemplate;
        private readonly Dictionary<string, object?> _parameters = new(StringComparer.Ordinal);
        private string _path;
        private string? _code;
        private object? _invalidValue;

        public ConstraintViolationBuilder(ExecutionContext context, string messageTemplate, IReadOnlyDictionary<string, object?>? parameters)
        {
            _context = context;
            _messageTemplate = messageTemplate;
            _path = context.PropertyPath;
            _invalidValue = context.Value;

            if (parameters is not null)
            {
                foreach (var kvp in parameters)
                    _parameters[kvp.Key] = kvp.Value;
            }
        }

        public IConstraintViolationBuilder AtPath(string path)
        {
            _path = Context.PropertyPath.Append(_path, path);
            return this;
        }

        public IConstraintViolationBuilder SetParameter(string key, object? value)
        {
            _parameters[key] = value;
            return this;
        }

        public IConstraintViolationBuilder SetCode(string? code)
        {
            _code = code;
            return this;
        }

        public IConstraintViolationBuilder SetInvalidValue(object? invalidValue)
        {
            _invalidValue = invalidValue;
            return this;
        }

        public void AddViolation()
        {
            var rendered = _messageTemplate;
            foreach (var (key, val) in _parameters)
                rendered = rendered.Replace(key, val?.ToString() ?? string.Empty, StringComparison.Ordinal);

            _context._violations.Add(new ConstraintViolation(
                _path,
                rendered,
                _invalidValue,
                _code,
                _parameters.Count > 0 ? new Dictionary<string, object?>(_parameters) : null));
        }
    }

    private sealed class ReferenceGroupComparer : IEqualityComparer<(object Instance, string Group)>
    {
        public static readonly ReferenceGroupComparer Instance = new();

        public bool Equals((object Instance, string Group) x, (object Instance, string Group) y)
            => ReferenceEquals(x.Instance, y.Instance) && string.Equals(x.Group, y.Group, StringComparison.Ordinal);

        public int GetHashCode((object Instance, string Group) obj)
            => HashCode.Combine(RuntimeHelpers.GetHashCode(obj.Instance), obj.Group);
    }
}
