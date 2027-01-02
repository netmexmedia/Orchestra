namespace Orchestra.Component.Lock.Strategy;

public interface IStrategy
{
    bool IsMet(int numberOfSuccesses, int numberOfItems);

    bool CanBeMet(int numberOfFailures, int numberOfItems);
}