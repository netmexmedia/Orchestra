using System.Text.Json;

namespace Orchestra.Contracts.HttpClient;

public interface IResponse : IAsyncDisposable, IDisposable
{
    ValueTask<int> GetStatusCodeAsync(CancellationToken cancellationToken = default);

    ValueTask<IReadOnlyDictionary<string, IReadOnlyList<string>>> GetHeadersAsync(
        bool throwOnError = true,
        CancellationToken cancellationToken = default);

    ValueTask<string> GetContentAsync(
        bool throwOnError = true,
        CancellationToken cancellationToken = default);

    ValueTask<byte[]> GetContentBytesAsync(
        bool throwOnError = true,
        CancellationToken cancellationToken = default);

    ValueTask<T> ToObjectAsync<T>(
        bool throwOnError = true,
        JsonSerializerOptions? serializerOptions = null,
        CancellationToken cancellationToken = default);

    ValueTask<JsonDocument> ToJsonDocumentAsync(
        bool throwOnError = true,
        CancellationToken cancellationToken = default);

    void Cancel();

    object? GetInfo(string? type = null);
}
