using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using NC.Structures;

namespace NC.Storage.Mongo;

/// <summary>
/// Writes only the id of a document that is stored in its own collection. Reading gives back a document that holds nothing but
/// the id, so whoever reads it has to load the rest.
/// </summary>
public sealed class ReferenceSerializer<T> : SerializerBase<T>
    where T : class, IIdentifiable
{
    readonly Func<int, T> _createFromId;

    public ReferenceSerializer(Func<int, T> createFromId)
    {
        _createFromId = createFromId;
    }

    public override void Serialize(BsonSerializationContext context, BsonSerializationArgs args, T value)
    {
        context.Writer.WriteInt32(value.Id);
    }

    public override T Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args)
    {
        return _createFromId(context.Reader.ReadInt32());
    }
}
