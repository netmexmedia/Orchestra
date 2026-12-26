using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.Service;

namespace Orchestra.Tests.Fixtures;

[AsController]
public sealed class YamlRouteDemoController
{
    public Response Hello() => new("From routes.yaml!", 200);
}
