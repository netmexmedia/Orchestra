using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Component.DependencyInjection;

namespace Orchestra.Tests.Fixtures;

public class SystemStatusBundle : IOrchestraBundle
{
    public void Build(ContainerBuilder container)
    {
        container.SetParameter("status.region", "eu-west-nl");
    }
}