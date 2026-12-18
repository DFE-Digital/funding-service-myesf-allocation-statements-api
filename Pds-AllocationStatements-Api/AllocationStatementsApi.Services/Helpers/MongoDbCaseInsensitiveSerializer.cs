using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace AllocationStatementsApi.Services.Helpers
{
    /// <summary>
    /// Case-Insensitive custom cerializer to resolve messy legacy data (e.g., Action/action, Name/name, Id/id).
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class MongoDbCaseInsensitiveSerializer<T> : SerializerBase<T> where T : class
    {
        private readonly IBsonSerializer<T> _defaultSerializer;

        public MongoDbCaseInsensitiveSerializer()
        {
            var classMap = BsonClassMap.LookupClassMap(typeof(T));
            _defaultSerializer = new BsonClassMapSerializer<T>(classMap);
        }

        public override T Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args)
        {
            var doc = BsonDocumentSerializer.Instance.Deserialize(context);
            var normalizedDoc = NormalizeKeys(doc);

            using var reader = new BsonDocumentReader(normalizedDoc);
            var newContext = BsonDeserializationContext.CreateRoot(reader);
            return _defaultSerializer.Deserialize(newContext, args);
        }

        public override void Serialize(BsonSerializationContext context, BsonSerializationArgs args, T value)
        {
            _defaultSerializer.Serialize(context, args, value);
        }

        private static BsonDocument NormalizeKeys(BsonDocument doc)
        {
            var result = new BsonDocument();
            foreach (var element in doc)
            {
                var value = element.Value is BsonDocument nestedDoc
                    ? NormalizeKeys(nestedDoc)
                    : element.Value is BsonArray array
                        ? NormalizeArray(array)
                        : element.Value;

                result[ToCamelCase(element.Name)] = value;
            }
            return result;
        }

        private static BsonArray NormalizeArray(BsonArray array)
        {
            var result = new BsonArray();
            foreach (var item in array)
            {
                result.Add(item is BsonDocument doc ? NormalizeKeys(doc) : item);
            }
            return result;
        }

        private static string ToCamelCase(string name)
        {
            if (string.IsNullOrEmpty(name) || char.IsLower(name[0]))
                return name;

            return char.ToLowerInvariant(name[0]) + name.Substring(1);
        }
    }
}
