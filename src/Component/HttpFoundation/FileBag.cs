namespace Orchestra.Component.HttpFoundation;

public class FileBag(IDictionary<string, object?>? parameters = null) : ParameterBag(parameters)
{
    public UploadedFile? GetFile(string key) => Get<UploadedFile>(key);

    public IReadOnlyDictionary<string, UploadedFile> AllFiles()
    {
        var result = new Dictionary<string, UploadedFile>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in All())
        {
            if (value is UploadedFile file)
                result[key] = file;
        }
        return result;
    }
}