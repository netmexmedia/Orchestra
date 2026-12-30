using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Component.Security.Authentication;

public interface IAuthenticationFailureHandler
{
    Task<Response?> OnAuthenticationFailureAsync(
        Request request,
        AuthenticationException exception,
        CancellationToken cancellationToken = default);
}