using Orchestra.Component.Routing.Attribute;
using Orchestra.Component.Routing.Exception;
using Orchestra.Contracts.Service;

namespace Orchestra.Bundle.WebProfilerBundle;

[AsController]
[Route("/_profiler")]
public class ProfilerController(ProfilerStorage storage)
{
    [Route("", methods: ["GET"])]
    public object Index() => new
    {
        recentProfiles = storage.Latest(15)
    };

    [Route("/{token}", methods: ["GET"])]
    public object Show(string token)
    {
        var profile = storage.Find(token);
        if (profile is null)
            throw new ResourceNotFoundException($"No profile found for token \"{token}\".");

        return profile;
    }
}