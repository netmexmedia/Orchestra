namespace Orchestra.Component.Serializer.NameConverter;

public interface INameConverter
{
    string Normalize(string propertyName);

    string Denormalize(string propertyName);
}