using Orchestra.Contracts.Security;

namespace Orchestra.Tests;

public record TestUser(string UserIdentifier, IReadOnlyList<string> Roles) : IUser;
