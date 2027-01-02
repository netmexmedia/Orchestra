namespace Orchestra.Contracts.Workflow;

public interface IMarkingStore<in TSubject>
{
    Marking GetMarking(TSubject subject);
    void SetMarking(TSubject subject, Marking marking, IReadOnlyDictionary<string, object?>? context = null);
}