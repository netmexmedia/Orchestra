using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Exception;

public class GoneHttpException(string message = "Gone.", System.Exception? inner = null)
    : HttpException(HttpStatusCodes.Gone, message, inner);