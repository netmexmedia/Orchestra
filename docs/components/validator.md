# Orchestra.Component.Validator

Validates .NET objects and DTOs using `System.ComponentModel.DataAnnotations` and normalizes violations into camelCase property paths.

## Dependencies
- `Orchestra.Contracts.Validator`

## Basic Usage

```csharp
var validator = new DataAnnotationsValidator();
var violations = validator.Validate(dto);

// Or validate and throw ValidationFailedException automatically:
validator.ValidateAndThrow(dto);
```

## Key Features & Extension Points
* `DataAnnotationsValidator`: Evaluates all property and object-level data annotation attributes and maps member names to camelCase `ConstraintViolation` entries.
* Custom Validators: Implement `IValidator` from `Orchestra.Contracts.Validator`.

## Exceptions (`IValidatorException` & `Orchestra.Contracts.Validator`)
| Exception                   | When Thrown                                                                                  |
|-----------------------------|----------------------------------------------------------------------------------------------|
| `ValidationFailedException` | Raised by `ValidateAndThrow(...)` or `[MapRequestPayload]` when constraint violations exist. |
| `ValidatorException`        | Base component exception for validator configuration or execution errors.                    |
