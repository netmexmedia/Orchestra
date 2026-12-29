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
            var resolvedDir = Path.GetFullPath(targetDirectory);
            Directory.CreateDirectory(resolvedDir);

            var sanitizedFileName = string.IsNullOrWhiteSpace(fileName)
                ? $"{Guid.NewGuid():N}{ClientOriginalExtension}"
                : Path.GetFileName(fileName);

            if (string.IsNullOrWhiteSpace(sanitizedFileName))
                throw new FileUploadException("The target file name cannot be empty.", ClientOriginalName);

            var fullPath = Path.GetFullPath(Path.Combine(resolvedDir, sanitizedFileName));
            var dirWithSeparator = resolvedDir.EndsWith(Path.DirectorySeparatorChar)
                ? resolvedDir
                : resolvedDir + Path.DirectorySeparatorChar;

            if (!fullPath.StartsWith(dirWithSeparator, StringComparison.Ordinal))
                throw new FileUploadException($"Invalid target file path \"{fileName}\".", ClientOriginalName);

            await using var source = OpenReadStream();
            await using var destination = File.Create(fullPath);
            await source.CopyToAsync(destination, cancellationToken);

            return fullPath;
        }
        catch (System.Exception ex) when (ex is not OperationCanceledException and not FileUploadException)
        {
            throw new FileUploadException(
                $"Could not move uploaded file \"{ClientOriginalName}\" to \"{targetDirectory}\".",
                ex,
                ClientOriginalName);
        }
    }
}
