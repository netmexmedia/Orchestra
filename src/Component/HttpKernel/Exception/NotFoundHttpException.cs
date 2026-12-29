using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Exception;

public class NotFoundHttpException(string message = "Not Found.", System.Exception? inner = null)
    : HttpException(HttpStatusCodes.NotFound, message, inner);