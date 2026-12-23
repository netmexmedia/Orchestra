using Orchestra.Bridge.Fluid;
using Orchestra.Bundle.FrameworkBundle.Controller;
using Orchestra.Component.Routing;
using Orchestra.Contracts.Service;

namespace OrchestraApp.Controller;

[AsController]
public class HomeController : AbstractController
{
    [Route("/", name: "app_home", methods: ["GET"])]
    [Template("home/index.html")]
    public object Index() => new
    {
        title = "Welcome to Orchestra",
        flashes = Session.ConsumeFlashes()
    };
}
