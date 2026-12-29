using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Exception;

public class ConflictHttpException(string message = "Conflict.", System.Exception? inner = null)
    : HttpException(HttpStatusCodes.Conflict, message, inner);