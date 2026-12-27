# Orchestra.Component.Workflow

Provides a finite state machine (`StateMachine<TSubject>`) with transition definitions, event-driven guard hooks, and post-transition events.

## Dependencies
- `Orchestra.Contracts.Workflow`
- `Orchestra.Contracts.EventDispatcher`

## Basic Usage

```csharp
var workflow = new StateMachine<BlogPost>("publishing", p => p.State, (p, s) => p.State = s, dispatcher)
    .AddTransition("submit_review", "draft", "review")
    .AddTransition("publish", "review", "published");

if (workflow.Can(post, "submit_review"))
{
    await workflow.ApplyAsync(post, "submit_review");
}
```

## Key Features & Extension Points
* Fluent Transitions: Define single or multi-source state transitions via `AddTransition(...)`.
* Guard Hooks (`GuardEvent<TSubject>`): Subscribe to `GuardEvent<TSubject>` on `IEventDispatcher` and call `SetBlocked(reason)` to dynamically block transitions.
* Completion Events (`TransitionCompletedEvent<TSubject>`): Dispatched after state updates commit.

## Exceptions (`IWorkflowException` & `Orchestra.Contracts.Workflow`)

| Exception                       | When Thrown                                                                                            |
|---------------------------------|--------------------------------------------------------------------------------------------------------|
| `TransitionNotAllowedException` | Attempting to apply a transition that is invalid for the current state or blocked by a guard listener. |
| `WorkflowDefinitionException`   | A transition is configured with empty or invalid source states.                                        |
