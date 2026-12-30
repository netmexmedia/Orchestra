using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Component.Security.Exception;

public class SecurityConfigurationException(string message)
    : InvalidOperationException(message), ISecurityException;