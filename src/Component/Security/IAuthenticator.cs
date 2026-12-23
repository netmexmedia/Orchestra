using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security;

public interface IAuthenticator
{
    bool Supports(Request request);
    Task<IUser> AuthenticateAsync(Request request, CancellationToken cancellationToken = default);
}