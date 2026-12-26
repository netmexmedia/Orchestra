namespace Orchestra.Bundle.MakerBundle.Generator;

public sealed record GeneratorResult(bool Success, string Message, IReadOnlyList<string> CreatedFiles)
{
    public static GeneratorResult Ok(string message, params string[] files)
        => new(true, message, files);

    public static GeneratorResult Fail(string message)
        => new(false, message, []);
}