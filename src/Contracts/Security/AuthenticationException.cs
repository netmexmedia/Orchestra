namespace Orchestra.Contracts.Security;

public class AuthenticationException(string message = "Authentication required.") : Exception(message);
