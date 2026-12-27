namespace Orchestra.Contracts.Security;

public interface IPasswordUpgrader
{
    Task UpgradePasswordAsync(
        IPasswordAuthenticatedUser user,
        string newHashedPassword,
        CancellationToken cancellationToken = default);
}