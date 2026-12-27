using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Hasher;

public sealed class PasswordHasherFactory : IPasswordHasherFactory
{
    private readonly Dictionary<Type, IPasswordHasher> _hashers;
    private readonly IPasswordHasher _defaultHasher;

    public PasswordHasherFactory(
        IPasswordHasher? defaultHasher = null,
        IReadOnlyDictionary<Type, IPasswordHasher>? hashers = null)
    {
        _defaultHasher = defaultHasher ?? new Pbkdf2PasswordHasher();
        _hashers = hashers is not null
            ? new Dictionary<Type, IPasswordHasher>(hashers)
            : new Dictionary<Type, IPasswordHasher>();
    }

    public IPasswordHasher GetPasswordHasher(IUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return GetPasswordHasher(user.GetType());
    }

    public IPasswordHasher GetPasswordHasher(Type userType)
    {
        ArgumentNullException.ThrowIfNull(userType);

        if (_hashers.TryGetValue(userType, out var exact))
            return exact;

        foreach (var (mappedType, hasher) in _hashers)
        {
            if (mappedType.IsAssignableFrom(userType))
                return hasher;
        }

        return _defaultHasher;
    }
}