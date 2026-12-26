# Orchestra.Component.Serializer

Serializes and deserializes objects to and from camelCase JSON with Symfony-style `[Groups]` attribute filtering and circular reference protection.

## Dependencies
- `Orchestra.Contracts.Serializer`

## Basic Usage

```csharp
var serializer = new GroupAwareJsonSerializer();

// Serialize only properties tagged with [Groups("public")]
var json = serializer.Serialize(user, ["public"]);

// Deserialize camelCase JSON back into a typed DTO
var userDto = serializer.Deserialize<UserDto>(json);
```

## Key Features & Extension Points
* `[Groups]` Filtering: Recursively normalizes objects, collections, and dictionaries to include only properties matching the active serialization groups.
* Cycle Protection: Tracks visited reference objects so circular graphs serialize back-references as null instead of overflowing the stack.
* Custom Serializers: Implement `ISerializer` from `Orchestra.Contracts.Serializer`.

## Exceptions (`ISerializerException`)

| Exception                | When Thrown                                                                              |
|--------------------------|------------------------------------------------------------------------------------------|
| `SerializationException` | Serialization or JSON deserialization fails due to malformed input or reflection errors. |
