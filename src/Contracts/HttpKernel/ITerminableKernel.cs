using Orchestra.Component.HttpFoundation;

namespace Orchestra.Contracts.HttpKernel;

public interface ITerminableKernel
{
    Task TerminateAsync(Request request, Response response, CancellationToken cancellationToken = default);
}