namespace Orchestra.Component.HttpKernel;

public static class HttpKernelEvents
{
    public const string Request = "kernel.request";
    public const string Controller = "kernel.controller";
    public const string ControllerArguments = "kernel.controller_arguments";
    public const string View = "kernel.view";
    public const string Response = "kernel.response";
    public const string FinishRequest = "kernel.finish_request";
    public const string Terminate = "kernel.terminate";
    public const string Exception = "kernel.exception";
}