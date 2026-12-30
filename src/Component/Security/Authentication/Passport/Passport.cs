using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Authentication.Passport;

public class Passport
{
    private readonly Dictionary<Type, IPassportBadge> _badges = [];
    private IUser? _user;

    public Passport(UserBadge userBadge, params IPassportBadge[] badges)
    {
        AddBadge(userBadge);
        foreach (var badge in badges)
            AddBadge(badge);
    }

    public UserBadge UserBadge => GetBadge<UserBadge>()!;

    public void AddBadge(IPassportBadge badge)
    {
        ArgumentNullException.ThrowIfNull(badge);
        _badges[badge.GetType()] = badge;
    }

    public bool HasBadge<TBadge>() where TBadge : class, IPassportBadge
        => _badges.ContainsKey(typeof(TBadge));

    public TBadge? GetBadge<TBadge>() where TBadge : class, IPassportBadge
        => _badges.TryGetValue(typeof(TBadge), out var badge) ? (TBadge)badge : null;

    public IEnumerable<IPassportBadge> Badges => _badges.Values;

    public async Task<IUser> GetUserAsync(IUserProvider? fallbackProvider = null, CancellationToken cancellationToken = default)
    {
        _user ??= await UserBadge.GetUserAsync(fallbackProvider, cancellationToken);
        return _user;
    }
}