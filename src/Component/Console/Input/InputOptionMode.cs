namespace Orchestra.Component.Console.Input;

[Flags]
public enum InputOptionMode
{
    ValueNone = 1,
    ValueRequired = 2,
    ValueOptional = 4,
    ValueIsArray = 8,
    ValueNegatable = 16
}