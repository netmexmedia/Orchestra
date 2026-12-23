using Orchestra.Contracts.Service;

namespace Orchestra.Tests;

public class TestConfigService(
    [Autowire(param: "app.env_label")] string envLabel,
    [Autowire(env: "TEST_SECRET")] string secret)
{
    public string Combined => $"{envLabel}:{secret}";
}