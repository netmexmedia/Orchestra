using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Exception;

public class AccessDeniedHttpException(string message = "Access Denied.", System.Exception? inner = null)
    : HttpException(HttpStatusCodes.Forbidden, message, inner);