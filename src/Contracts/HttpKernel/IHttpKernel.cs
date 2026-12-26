using Orchestra.Component.HttpFoundation;

namespace Orchestra.Contracts.HttpKernel;

public interface IHttpKernel
{
    Task<Response> HandleAsync(Request request, CancellationToken cancellationToken = default);
}