namespace Orchestra.Contracts.Serializer;

public interface IDenormalizerAware
{
    void SetDenormalizer(IDenormalizer denormalizer);
}