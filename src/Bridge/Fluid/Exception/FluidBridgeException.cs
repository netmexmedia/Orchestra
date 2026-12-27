namespace Orchestra.Bridge.Fluid.Exception;

public class FluidBridgeException : InvalidOperationException, IFluidBridgeException
{
    public FluidBridgeException(string message)
        : base(message)
    {
    }

    public FluidBridgeException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}