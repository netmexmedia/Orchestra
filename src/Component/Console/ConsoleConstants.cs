namespace Orchestra.Component.Console;

public static class ConsoleConstants
{
    public const string DefaultAppName = "Orchestra Console";
    public const string DefaultVersion = "0.2.0";

    public const string ListCommand = "list";
    public const string HelpCommand = "help";
    public const string HelpLongOption = "--help";
    public const string HelpShortOption = "-h";
    public const string QuietLongOption = "--quiet";
    public const string QuietShortOption = "-q";
    public const string VerboseLongOption = "--verbose";
    public const string VerboseShortOption = "-v";
    public const string VersionLongOption = "--version";
    public const string VersionShortOption = "-V";
    public const string AnsiLongOption = "--ansi";
    public const string NoAnsiLongOption = "--no-ansi";
    public const string NoInteractionLongOption = "--no-interaction";
    public const string NoInteractionShortOption = "-n";

    public const string LongOptionPrefix = "--";
    public const char ShortOptionPrefix = '-';

    public const string SuccessPrefix = " [OK] ";
    public const string ErrorPrefix = " [ERROR] ";
    public const string NotePrefix = " ! [NOTE] ";
}