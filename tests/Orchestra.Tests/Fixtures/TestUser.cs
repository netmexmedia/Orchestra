using Orchestra.Contracts.Security;

namespace Orchestra.Tests.Fixtures;

public record TestUser(string UserIdentifier, IReadOnlyList<string> Roles) : IUser;
