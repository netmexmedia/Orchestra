using Orchestra.Bridge.Fluid;
using Orchestra.Bundle.FrameworkBundle.Controller;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.Security.Core;
using Orchestra.Contracts.HttpKernel;

namespace Orchestra.Bundle.FrameworkBundle.EventListener;

internal sealed class ControllerContextListener(IOrchestraContainer container)
{
    public void OnKernelController(ControllerEvent @event)
    {
        if (@event.ControllerInstance is not AbstractController controller)
            return;

        controller.CurrentRequest = @event.Request;
        controller.SecurityContext = container.Has(typeof(SecurityContext)) ? container.Get<SecurityContext>() : null;
        controller.FluidRenderer = container.Has(typeof(FluidRenderer)) ? container.Get<FluidRenderer>() : null;
        controller.HttpKernel = container.Has(typeof(IHttpKernel)) ? container.Get<IHttpKernel>() : null;
    }
}