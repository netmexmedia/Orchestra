using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Hasher;

public sealed class MigratingPasswordHasher(
    IPasswordHasher bestHasher,
    params IPasswordHasher[] extraHashers) : IPasswordHasher
{
    public string Hash(string plainPassword)
        => bestHasher.Hash(plainPassword);

    public bool Verify(string hashedPassword, string plainPassword)
    {
        if (bestHasher.Verify(hashedPassword, plainPassword))
            return true;

        foreach (var extra in extraHashers)
        {
            if (extra.Verify(hashedPassword, plainPassword))
                return true;
        }

        return false;
    }

    public bool NeedsRehash(string hashedPassword)
        => bestHasher.NeedsRehash(hashedPassword);
}