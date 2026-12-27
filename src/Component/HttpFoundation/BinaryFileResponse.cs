using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Orchestra.Component.HttpFoundation.Exception;

namespace Orchestra.Component.HttpFoundation;

public class BinaryFileResponse : Response
{
    private static readonly Dictionary<string, string> ExtensionMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".txt"] = "text/plain; charset=utf-8",
        [".html"] = "text/html; charset=utf-8",
        [".htm"] = "text/html; charset=utf-8",
        [".css"] = "text/css; charset=utf-8",
        [".js"] = "application/javascript; charset=utf-8",
        [".json"] = "application/json; charset=utf-8",
        [".xml"] = "application/xml; charset=utf-8",
        [".pdf"] = "application/pdf",
        [".zip"] = "application/zip",
        [".gz"] = "application/gzip",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".svg"] = "image/svg+xml",
        [".webp"] = "image/webp",
        [".ico"] = "image/x-icon",
        [".csv"] = "text/csv; charset=utf-8",
        [".mp4"] = "video/mp4",
        [".woff2"] = "font/woff2"
    };

    public FileInfo File { get; }
    public ContentDisposition Disposition { get; private set; }
    public string DownloadFileName { get; private set; }
    public bool DeleteFileAfterSend { get; set; }

    public BinaryFileResponse(
        string filePath,
        int statusCode = HttpStatusCodes.Ok,
        IDictionary<string, object?>? headers = null,
        ContentDisposition contentDisposition = ContentDisposition.Attachment,
        string? fileName = null,
        bool autoEtag = true,
        bool autoLastModified = true)
        : this(new FileInfo(filePath), statusCode, headers, contentDisposition, fileName, autoEtag, autoLastModified)
    {
    }

    public BinaryFileResponse(
        FileInfo file,
        int statusCode = HttpStatusCodes.Ok,
        IDictionary<string, object?>? headers = null,
        ContentDisposition contentDisposition = ContentDisposition.Attachment,
        string? fileName = null,
        bool autoEtag = true,
        bool autoLastModified = true)
        : base(string.Empty, statusCode, headers)
    {
        if (!file.Exists)
            throw new FileNotFoundHttpFoundationException(file.FullName);

        File = file;
        DownloadFileName = string.IsNullOrWhiteSpace(fileName) ? file.Name : fileName;

        if (headers is null || !headers.ContainsKey(HttpHeaders.ContentType))
        {
            Headers.Set(HttpHeaders.ContentType, DetectMimeType(file.Extension));
        }

        Headers.Set(HttpHeaders.ContentLength, file.Length);
        SetContentDisposition(contentDisposition, DownloadFileName);

        if (autoLastModified && !Headers.Has(HttpHeaders.LastModified))
        {
            Headers.Set(HttpHeaders.LastModified, file.LastWriteTimeUtc.ToString("R", CultureInfo.InvariantCulture));
        }

        if (autoEtag && !Headers.Has(HttpHeaders.ETag))
        {
            Headers.Set(HttpHeaders.ETag, ComputeETag(file));
        }
    }

    public void SetContentDisposition(ContentDisposition disposition, string? fileName = null)
    {
        Disposition = disposition;
        if (!string.IsNullOrWhiteSpace(fileName))
            DownloadFileName = fileName;

        var mode = disposition == ContentDisposition.Inline ? "inline" : "attachment";
        var asciiFallback = SanitizeAsciiFileName(DownloadFileName);
        var encodedUtf8 = Uri.EscapeDataString(DownloadFileName);

        Headers.Set(
            HttpHeaders.ContentDisposition,
            $"{mode}; filename=\"{asciiFallback}\"; filename*=UTF-8''{encodedUtf8}");
    }

    public Stream OpenReadStream() => File.OpenRead();

    public async Task WriteToAsync(Stream destination, CancellationToken cancellationToken = default)
    {
        await using (var source = OpenReadStream())
        {
            await source.CopyToAsync(destination, cancellationToken);
        }

        if (DeleteFileAfterSend && File.Exists)
        {
            File.Delete();
        }
    }

    private static string DetectMimeType(string extension)
        => ExtensionMimeTypes.TryGetValue(extension, out var mime)
            ? mime
            : MediaTypes.ApplicationOctetStream;

    private static string SanitizeAsciiFileName(string name)
    {
        var sb = new StringBuilder(name.Length);
        foreach (var ch in name)
        {
            sb.Append(ch is >= (char)0x20 and <= (char)0x7E and not '"' and not '\\' ? ch : '_');
        }
        return sb.ToString();
    }

    private static string ComputeETag(FileInfo file)
    {
        var raw = $"{file.FullName}:{file.Length}:{file.LastWriteTimeUtc.Ticks}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return $"\"{Convert.ToHexString(hash[..16]).ToLowerInvariant()}\"";
    }
}
