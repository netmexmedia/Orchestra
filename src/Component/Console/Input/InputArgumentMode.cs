namespace Orchestra.Component.Console.Input;

[Flags]
public enum InputArgumentMode
{
    Required = 1,
    Optional = 2,
    IsArray = 4
}