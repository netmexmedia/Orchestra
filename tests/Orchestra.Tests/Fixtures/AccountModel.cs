using Orchestra.Contracts.Serializer.Attribute;

namespace Orchestra.Tests.Fixtures;

public record AccountModel(
    [property: Groups("user:public", "user:admin")] string Email,
    [property: Groups("user:admin")] string SecretNotes,
    string InternalHash // No [Groups] -> never serialized when groups are active!
);
