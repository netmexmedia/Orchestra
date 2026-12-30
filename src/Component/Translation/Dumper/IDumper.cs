namespace Orchestra.Component.Translation.Dumper;

public interface IDumper
{
    void Dump(IMessageCatalogue messages, IDictionary<string, object?>? options = null);
}