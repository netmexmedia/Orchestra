namespace Orchestra.Contracts.Security;

public interface IPasswordHasher
{
    string Hash(string plainPassword);
    bool Verify(string hashedPassword, string plainPassword);
    bool NeedsRehash(string hashedPassword);
}