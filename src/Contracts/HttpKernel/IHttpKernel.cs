using Orchestra.Component.HttpFoundation;

namespace Orchestra.Contracts.HttpKernel;

public interface IHttpKernel
{
    Task<Response> HandleAsync(Request request, CancellationToken cancellationToken = default);

    Task<Response> HandleAsync(
        Request request,
        HttpRequestType requestType,
        bool catchExceptions = true,
        CancellationToken cancellationToken = default)
        => HandleAsync(request, cancellationToken);
}