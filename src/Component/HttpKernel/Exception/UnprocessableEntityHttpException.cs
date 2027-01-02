using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Exception;

public class UnprocessableEntityHttpException(string message = "Unprocessable Entity.", System.Exception? inner = null)
    : HttpException(HttpStatusCodes.UnprocessableEntity, message, inner);