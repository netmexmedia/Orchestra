using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Component.Security.Authentication;

public interface IAccessDeniedHandler
{
    Task<Response?> HandleAsync(
        Request request,
        AccessDeniedException accessDeniedException,
        CancellationToken cancellationToken = default);
}