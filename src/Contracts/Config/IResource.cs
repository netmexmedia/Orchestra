namespace Orchestra.Contracts.Config;

public interface IResource
{
    string ResourcePath { get; }
    bool IsFresh(DateTimeOffset timestamp);
}