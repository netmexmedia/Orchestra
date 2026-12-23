namespace Orchestra.Bundle.FluidBundle;

// Todo Perhaps we need to figure out a better place for this, For now we have it here and things work
public sealed record FluidOptions(string TemplatesPath, bool Debug = true);