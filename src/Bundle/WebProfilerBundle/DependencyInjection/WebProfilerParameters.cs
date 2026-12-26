namespace Orchestra.Bundle.WebProfilerBundle.DependencyInjection;

public static class WebProfilerParameters
{
    public const string Alias = "web_profiler";

    public const string Toolbar = "web_profiler.toolbar";
    public const string MaxProfiles = "web_profiler.max_profiles";

    public const string ToolbarConfigKey = "toolbar";
    public const string MaxProfilesConfigKey = "max_profiles";

    public const bool DefaultToolbarEnabled = true;
    public const int DefaultMaxProfiles = 50;
}