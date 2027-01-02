using Orchestra.Component.Workflow.Exception;

namespace Orchestra.Component.Workflow.Validator;

public sealed class StateMachineValidator : IWorkflowValidator
{
    private readonly DefinitionValidator _baseValidator = new();

    public void Validate(Definition definition, string workflowName)
    {
        _baseValidator.Validate(definition, workflowName);

        if (definition.InitialPlaces.Count != 1)
        {
            throw new WorkflowDefinitionException(
                $"StateMachine \"{workflowName}\" must have exactly one initial place, but found {definition.InitialPlaces.Count}.");
        }

        foreach (var transition in definition.Transitions)
        {
            if (transition.Tos.Count != 1)
            {
                throw new WorkflowDefinitionException(
                    $"Transition \"{transition.Name}\" in StateMachine \"{workflowName}\" must have exactly 1 target place, but defines {transition.Tos.Count}.");
            }
        }
    }
}