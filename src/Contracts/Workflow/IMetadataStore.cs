namespace Orchestra.Contracts.Workflow;

public interface IMetadataStore
{
    IReadOnlyDictionary<string, object?> GetWorkflowMetadata();
    IReadOnlyDictionary<string, object?> GetPlaceMetadata(string place);
    IReadOnlyDictionary<string, object?> GetTransitionMetadata(Transition transition);
}