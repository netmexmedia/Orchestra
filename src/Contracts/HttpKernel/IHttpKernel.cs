namespace Orchestra.Contracts.HttpKernel;

public interface IHttpKernel<in TRequest, TResponse>
{
    Task<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken = default);
}