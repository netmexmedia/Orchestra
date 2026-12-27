namespace Orchestra.Contracts.Config;

public interface IConfiguration
{
    ITreeBuilder GetConfigTreeBuilder();
}