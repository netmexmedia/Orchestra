namespace Orchestra.Component.Cache.Marshaller;

public interface ICacheMarshaller
{
    byte[] Marshall(CacheEnvelope envelope);

    CacheEnvelope Unmarshall(ReadOnlySpan<byte> payload);
}