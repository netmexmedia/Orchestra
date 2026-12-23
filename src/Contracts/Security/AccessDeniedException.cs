namespace Orchestra.Contracts.Security;

public class AccessDeniedException(string message = "Access Denied.") : Exception(message);
