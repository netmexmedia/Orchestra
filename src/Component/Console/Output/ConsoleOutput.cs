namespace Orchestra.Component.Console.Output;

public class ConsoleOutput
{
    public virtual void WriteLine(string message = "") => System.Console.WriteLine(message);

    public virtual void Success(string message)
    {
        System.Console.ForegroundColor = ConsoleColor.Green;
        System.Console.WriteLine($"{ConsoleConstants.SuccessPrefix}{message}");
        System.Console.ResetColor();
    }

    public virtual void Error(string message)
    {
        System.Console.ForegroundColor = ConsoleColor.Red;
        System.Console.Error.WriteLine($"{ConsoleConstants.ErrorPrefix}{message}");
        System.Console.ResetColor();
    }
}