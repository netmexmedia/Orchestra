namespace Orchestra.Component.DependencyInjection.Compiler;

public enum PassConfigType
{
    BeforeOptimization = 0,
    Optimization = 1,
    BeforeRemoving = 2,
    AfterRemoving = 3
}