namespace Orchestra.Component.Console.Helper;

public interface IHelper
{
    string Name { get; }
    HelperSet? HelperSet { get; set; }
}