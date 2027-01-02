using Orchestra.Component.Workflow.Exception;

namespace Orchestra.Component.Workflow.Validator;

public sealed class DefinitionValidator : IWorkflowValidator
{
    public void Validate(Definition definition, string workflowName)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentException.ThrowIfNullOrWhiteSpace(workflowName);

        if (definition.Places.Count == 0)
            throw new WorkflowDefinitionException($"Workflow \"{workflowName}\" must define at least one place.");

        if (definition.InitialPlaces.Count == 0)
            throw new WorkflowDefinitionException($"Workflow \"{workflowName}\" must define at least one initial place.");

        foreach (var initial in definition.InitialPlaces)
        {
            if (!definition.HasPlace(initial))
                throw new WorkflowDefinitionException($"Initial place \"{initial}\" is not registered in workflow \"{workflowName}\".");
        }

        // Ensure no duplicate identical (name, froms, tos) transitions exist
        var seen = new HashSet<(string Name, string FromKey, string ToKey)>();
        foreach (var transition in definition.Transitions)
        {
            var fromKey = string.Join('\0', transition.Froms);
            var toKey = string.Join('\0', transition.Tos);
            if (!seen.Add((transition.Name, fromKey, toKey)))
            {
                throw new WorkflowDefinitionException(
                    $"Workflow \"{workflowName}\" contains duplicate transition \"{transition.Name}\" with identical source and target places.");
            }
        }
    }
}