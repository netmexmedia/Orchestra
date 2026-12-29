namespace Orchestra.Contracts.Serializer;

public interface ISerializerAware
{
    void SetSerializer(ISerializer serializer);
}