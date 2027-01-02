using System.Collections;

namespace Orchestra.Contracts.Validator;

public sealed class ConstraintViolationList : IReadOnlyList<ConstraintViolation>
{
    private readonly List<ConstraintViolation> _violations = [];

    public ConstraintViolationList()
    {
    }

    public ConstraintViolationList(IEnumerable<ConstraintViolation> violations)
    {
        ArgumentNullException.ThrowIfNull(violations);
        _violations.AddRange(violations);
    }

    public int Count => _violations.Count;

    public ConstraintViolation this[int index] => _violations[index];

    public void Add(ConstraintViolation violation)
    {
        ArgumentNullException.ThrowIfNull(violation);
        _violations.Add(violation);
    }

    public void AddAll(IEnumerable<ConstraintViolation> violations)
    {
        ArgumentNullException.ThrowIfNull(violations);
        _violations.AddRange(violations);
    }

    public bool Has(int index) => index >= 0 && index < _violations.Count;

    public IEnumerator<ConstraintViolation> GetEnumerator() => _violations.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public override string ToString()
        => string.Join(Environment.NewLine, _violations.Select(v =>
            string.IsNullOrEmpty(v.PropertyPath) ? v.Message : $"{v.PropertyPath}: {v.Message}"));
}