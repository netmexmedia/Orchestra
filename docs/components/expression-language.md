# Orchestra.Component.ExpressionLanguage

Evaluates dynamic boolean and scalar expressions supporting logical operators, comparisons, dot-path property navigation, and custom functions.

## Dependencies
- `Orchestra.Contracts.ExpressionLanguage`

## Basic Usage

```csharp
var evaluator = new ExpressionEvaluator();
evaluator.RegisterFunction("is_granted", args => securityContext.IsGranted(args[0]!.ToString()!));

var allowed = evaluator.EvaluateBool(
    "is_granted('ROLE_EDITOR') and user.isActive",
    new Dictionary<string, object?> { ["user"] = currentUser });
```

## Key Features & Extension Points
* Operators: Supports `and``/&&,` `or`/`||`, `not`/`!`, `==`, `!=`, `>`, `<`, `>=`, `<=`, and nested parentheses.
* Dot-Path Resolution: Traverses object properties, fields, and dictionaries case-insensitively (`user.profile.age`).
* Custom Functions: Register functions via `RegisterFunction(name, implementation)`.

## Exceptions (`IExpressionLanguageException`)

| Exception              | When Thrown                                                                                         |
|------------------------|-----------------------------------------------------------------------------------------------------|
| `SyntaxErrorException` | An expression contains unbalanced parentheses, calls an unregistered function, or fails evaluation. |
