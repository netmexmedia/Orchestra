using System.Reflection;

namespace Orchestra.Component.Routing.Loader;

public record ControllerReference(Type ControllerType, MethodInfo Method);