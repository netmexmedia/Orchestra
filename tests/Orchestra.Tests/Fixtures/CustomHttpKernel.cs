using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.HttpKernel;

namespace Orchestra.Tests.Fixtures;

public sealed class CustomHttpKernel : IHttpKernel
{
    public Task<Response> HandleAsync(Request request, CancellationToken cancellationToken = default)
        => Task.FromResult(new Response("Handled by CustomHttpKernel!", 202));
}