namespace Orchestra.Contracts.Console;

public interface IStyle
{
    void Title(string message);
    void Section(string message);
    void Listing(IEnumerable<string> elements);
    void Text(string message);
    void Text(IEnumerable<string> messages);
    void Comment(string message);
    void Success(string message);
    void Error(string message);
    void Warning(string message);
    void Note(string message);
    void Caution(string message);
    void Table(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows);
    void HorizontalTable(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows);
    void DefinitionList(IEnumerable<KeyValuePair<string, string>> definitions);
    string? Ask(string question, string? defaultValue = null, Func<string?, string?>? validator = null);
    string? AskHidden(string question, Func<string?, string?>? validator = null);
    bool Confirm(string question, bool defaultValue = true);
    string Choice(string question, IReadOnlyList<string> choices, string? defaultValue = null);
    void NewLine(int count = 1);
    void ProgressStart(int max = 0);
    void ProgressAdvance(int step = 1);
    void ProgressFinish();
}