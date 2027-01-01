namespace Orchestra.Contracts.Notifier;

public static class NotificationImportance
{
    public const string Urgent = "urgent";
    public const string High = "high";
    public const string Medium = "medium";
    public const string Low = "low";

    public static bool IsValid(string? importance) =>
        importance is not null && (
            string.Equals(importance, Urgent, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(importance, High, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(importance, Medium, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(importance, Low, StringComparison.OrdinalIgnoreCase));
}