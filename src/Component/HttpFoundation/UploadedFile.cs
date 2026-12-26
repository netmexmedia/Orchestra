using Orchestra.Component.HttpFoundation.Exception;

namespace Orchestra.Component.HttpFoundation;

public class UploadedFile(
    string clientOriginalName,
    string mimeType,
    long size,
    Func<Stream> openReadStream)
{
    public string ClientOriginalName { get; } = clientOriginalName;
    public string ClientOriginalExtension => Path.GetExtension(ClientOriginalName);
    public string MimeType { get; } = mimeType;
    public long Size { get; } = size;

    public Stream OpenReadStream() => openReadStream();

    public async Task<string> MoveAsync(string targetDirectory, string? fileName = null, CancellationToken cancellationToken = default)
    {
        try
        {
            Directory.CreateDirectory(targetDirectory);
            var safeName = fileName ?? $"{Guid.NewGuid():N}{ClientOriginalExtension}";
            var fullPath = Path.Combine(targetDirectory, safeName);

            await using var source = OpenReadStream();
            await using var destination = File.Create(fullPath);
            await source.CopyToAsync(destination, cancellationToken);

            return fullPath;
        }
        catch (System.Exception ex) when (ex is not OperationCanceledException)
        {
            throw new FileUploadException(
                $"Could not move uploaded file \"{ClientOriginalName}\" to \"{targetDirectory}\".",
                ex,
                ClientOriginalName);
        }
    }
}