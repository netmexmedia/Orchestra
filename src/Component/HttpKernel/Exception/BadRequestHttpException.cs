using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Exception;

public class BadRequestHttpException(string message, System.Exception? inner = null)
    : HttpException(HttpStatusCodes.BadRequest, message, inner);