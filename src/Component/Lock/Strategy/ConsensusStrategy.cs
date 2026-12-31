namespace Orchestra.Component.Lock.Strategy;

public sealed class ConsensusStrategy : IStrategy
{
    public bool IsMet(int numberOfSuccesses, int numberOfItems)
        => numberOfItems > 0 && numberOfSuccesses > numberOfItems / 2;

    public bool CanBeMet(int numberOfFailures, int numberOfItems)
        => numberOfItems > 0 && numberOfFailures <= (numberOfItems - 1) / 2;
}