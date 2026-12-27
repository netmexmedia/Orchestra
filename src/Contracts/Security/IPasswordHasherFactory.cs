namespace Orchestra.Contracts.Security;

public interface IPasswordHasherFactory
{
    IPasswordHasher GetPasswordHasher(IUser user);
    IPasswordHasher GetPasswordHasher(Type userType);
}