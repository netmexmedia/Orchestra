namespace Orchestra.Component.HttpKernel.Exception;

public class ControllerViewException(string message)
    : InvalidOperationException(message), IHttpKernelException;