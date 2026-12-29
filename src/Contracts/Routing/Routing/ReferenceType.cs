namespace Orchestra.Contracts.Routing;

public enum ReferenceType
{
    /// <summary>Generates an absolute URL with scheme and host, e.g. "https://example.com".</summary>
    AbsoluteUrl = 0,

    /// <summary>Generates an absolute path from the root, e.g. "/dir/file".</summary>
    AbsolutePath = 1,

    /// <summary>Generates a relative path from the current request path, e.g. "../parent-file".</summary>
    RelativePath = 2,

    /// <summary>Generates a network path without scheme, e.g. "example.com".</summary>
    NetworkPath = 3
}