using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Component.Security.Exception;

public class InvalidCsrfTokenException(string message = "Invalid CSRF token.")
    : AccessDeniedException(message), ISecurityException;