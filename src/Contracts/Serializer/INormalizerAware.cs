namespace Orchestra.Contracts.Serializer;

public interface INormalizerAware
{
    void SetNormalizer(INormalizer normalizer);
}