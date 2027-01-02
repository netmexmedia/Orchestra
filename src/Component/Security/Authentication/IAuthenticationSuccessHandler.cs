using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Authentication;

public interface IAuthenticationSuccessHandler
{
    Task<Response?> OnAuthenticationSuccessAsync(
        Request request,
        IToken token,
        CancellationToken cancellationToken = default);
}