using Orchestra.Component.HttpKernel.Event;
using Orchestra.Contracts.Service;

namespace Orchestra.Tests;

[AsEventListener]
public class TestResponseHeaderListener
{
    public void InvokeAsync(ResponseEvent @event)
        => @event.Response.Headers.Set("X-Test-Header", "Orchestra-Test");
}