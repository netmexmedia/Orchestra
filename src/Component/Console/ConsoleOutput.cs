namespace Orchestra.Component.Console;

public class ConsoleOutput
{
    public virtual void WriteLine(string message = "") => System.Console.WriteLine(message);

    public virtual void Success(string message)
    {
        System.Console.ForegroundColor = ConsoleColor.Green;
        System.Console.WriteLine($" [OK] {message}");
        System.Console.ResetColor();
    }

    public virtual void Error(string message)
    {
        System.Console.ForegroundColor = ConsoleColor.Red;
        System.Console.Error.WriteLine($" [ERROR] {message}");
        System.Console.ResetColor();
    }
}