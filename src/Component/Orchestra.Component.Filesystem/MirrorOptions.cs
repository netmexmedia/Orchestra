namespace Orchestra.Component.Filesystem;

public sealed record MirrorOptions
{
    public bool Override { get; init; }

    public bool CopyOnWindows { get; init; }

    public bool Delete { get; init; }
}