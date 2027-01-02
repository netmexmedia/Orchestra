using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Exception;

public class MethodNotAllowedHttpException(
    IEnumerable<string> allowedMethods,
    string message = "Method Not Allowed.",
    System.Exception? inner = null)
    : HttpException(
        HttpStatusCodes.MethodNotAllowed,
        message,
        inner,
        headers: new Dictionary<string, string> { [HttpKernelHeaders.Allow] = string.Join(", ", allowedMethods) })
{
    public IReadOnlyList<string> AllowedMethods { get; } = allowedMethods as IReadOnlyList<string> ?? [.. allowedMethods];
}