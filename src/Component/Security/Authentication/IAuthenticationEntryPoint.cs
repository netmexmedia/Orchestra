using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Component.Security.Authentication;

public interface IAuthenticationEntryPoint
{
    Task<Response> StartAsync(
        Request request,
        AuthenticationException? authException = null,
        CancellationToken cancellationToken = default);
}