namespace Orchestra.Contracts.Security.Exception;

public class LogoutException(
    string message = "Logout failed.",
    System.Exception? innerException = null) : System.Exception(message, innerException), ISecurityException;