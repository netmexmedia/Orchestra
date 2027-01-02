using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Exception;

public class UnauthorizedHttpException(string challenge, string message = "Unauthorized.", System.Exception? inner = null)
    : HttpException(
        HttpStatusCodes.Unauthorized,
        message,
        inner,
        headers: new Dictionary<string, string> { [HttpHeaders.WwwAuthenticate] = challenge });