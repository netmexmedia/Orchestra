using Orchestra.Component.HttpFoundation;

namespace Orchestra.Bundle.WebProfilerBundle.Collector;

public interface IDataCollector
{
    string Name { get; }
    string Label { get; }
    void Collect(Request request, Response response, System.Exception? exception = null);
    IReadOnlyDictionary<string, object?> GetData();
    void Reset();
}