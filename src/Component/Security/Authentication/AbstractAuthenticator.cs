using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Security.Authentication.Passport;
using Orchestra.Component.Security.Authentication.Token;
using Orchestra.Component.Security.Exception;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Component.Security.Authentication;

public abstract class AbstractAuthenticator(
    IUserProvider? userProvider = null,
    IPasswordHasherFactory? hasherFactory = null,
    ICsrfTokenManager? csrfTokenManager = null,
    IPasswordUpgrader? passwordUpgrader = null,
    IUserChecker? userChecker = null) : IAuthenticator
{
    private static readonly string DummyPasswordHash =
        new Hasher.Pbkdf2PasswordHasher(iterations: 10_000).Hash("orchestra_dummy_password_timing_guard");

    public abstract bool Supports(Request request);

    public abstract Task<Passport.Passport> AuthenticatePassportAsync(
        Request request,
        CancellationToken cancellationToken = default);

    public async Task<IUser> AuthenticateAsync(Request request, CancellationToken cancellationToken = default)
    {
        var passport = await AuthenticatePassportAsync(request, cancellationToken);

        var csrfBadge = passport.GetBadge<CsrfTokenBadge>();
        if (csrfBadge is not null)
        {
            if (csrfTokenManager is null)
                throw new SecurityConfigurationException("ICsrfTokenManager is required to validate CsrfTokenBadge.");

            if (!csrfTokenManager.IsTokenValid(new CsrfToken(csrfBadge.CsrfTokenId, csrfBadge.CsrfToken)))
                throw new InvalidCsrfTokenException("Invalid CSRF token.");

            csrfBadge.MarkResolved();
        }

        IUser user;
        try
        {
            user = await passport.GetUserAsync(userProvider, cancellationToken);
        }
        catch (UserNotFoundException)
        {
            VerifyDummyPasswordIfNeeded(passport);
            throw new BadCredentialsException("Invalid credentials.");
        }

        userChecker?.CheckPreAuth(user);

        var passwordBadge = passport.GetBadge<PasswordCredentials>();
        if (passwordBadge is not null)
        {
            if (hasherFactory is null)
                throw new SecurityConfigurationException("IPasswordHasherFactory is required to validate PasswordCredentials.");

            if (user is not IPasswordAuthenticatedUser pwdUser || string.IsNullOrEmpty(pwdUser.Password))
            {
                VerifyDummyPasswordIfNeeded(passport);
                throw new BadCredentialsException("User does not support password authentication.");
            }

            var hasher = hasherFactory.GetPasswordHasher(user);
            if (!hasher.Verify(pwdUser.Password, passwordBadge.Password))
                throw new BadCredentialsException("Invalid credentials.");

            if (passwordUpgrader is not null && hasher.NeedsRehash(pwdUser.Password))
            {
                var newHash = hasher.Hash(passwordBadge.Password);
                await passwordUpgrader.UpgradePasswordAsync(pwdUser, newHash, cancellationToken);
            }

            passwordBadge.MarkResolved();
        }

        userChecker?.CheckPostAuth(user);

        foreach (var badge in passport.Badges)
        {
            if (!badge.IsResolved)
                throw new AuthenticationException($"Authentication badge \"{badge.GetType().Name}\" was not resolved.");
        }

        return user;
    }

    public virtual IToken CreateToken(IUser user, string firewallName)
        => new PostAuthenticationToken(user, firewallName, user.Roles);

    public virtual Task<Response?> OnAuthenticationSuccessAsync(
        Request request,
        IToken token,
        string firewallName,
        CancellationToken cancellationToken = default)
        => Task.FromResult<Response?>(null);

    public virtual Task<Response?> OnAuthenticationFailureAsync(
        Request request,
        AuthenticationException exception,
        CancellationToken cancellationToken = default)
        => Task.FromResult<Response?>(null);

    private void VerifyDummyPasswordIfNeeded(Passport.Passport passport)
    {
        var passwordBadge = passport.GetBadge<PasswordCredentials>();
        if (passwordBadge is null)
            return;

        if (hasherFactory is not null)
        {
            var dummyHasher = hasherFactory.GetPasswordHasher(typeof(IUser));
            dummyHasher.Verify(DummyPasswordHash, passwordBadge.Password);
        }
    }
}
