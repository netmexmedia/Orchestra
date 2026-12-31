namespace Orchestra.Component.Lock.Strategy;

public sealed class UnanimousStrategy : IStrategy
{
    public bool IsMet(int numberOfSuccesses, int numberOfItems)
        => numberOfItems > 0 && numberOfSuccesses == numberOfItems;

    public bool CanBeMet(int numberOfFailures, int numberOfItems)
        => numberOfItems > 0 && numberOfFailures == 0;
}