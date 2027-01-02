using System.Text;
using Orchestra.Component.Translation.Exception;

namespace Orchestra.Component.Translation.Dumper;

public abstract class FileDumper : IDumper
{
    public void Dump(IMessageCatalogue messages, IDictionary<string, object?>? options = null)
    {
        ArgumentNullException.ThrowIfNull(messages);

        if (options is null || !options.TryGetValue("path", out var pathObj) || pathObj is not string path || string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidArgumentException("The file dumper requires a non-empty \"path\" option.");
        }

        Directory.CreateDirectory(path);

        var filePattern = options.TryGetValue("default_output_format", out var fmtObj) && fmtObj is string fmt && !string.IsNullOrWhiteSpace(fmt)
            ? fmt
            : "{0}.{1}." + Extension;

        foreach (var domain in messages.Domains)
        {
            LocaleValidator.AssertSafeDomain(domain);
            var fullPath = Path.Combine(path, string.Format(filePattern, domain, messages.Locale));
            var content = FormatCatalogue(messages, domain, options);
            File.WriteAllText(fullPath, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }
    }

    public abstract string FormatCatalogue(
        IMessageCatalogue messages,
        string domain,
        IDictionary<string, object?>? options = null);

    protected abstract string Extension { get; }
}