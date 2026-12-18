using AllocationStatementsApi.Services.Helpers;
using AllocationStatementsApi.Services.Interfaces.IFileMetadata.Models;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson.Serialization.Serializers;
using Newtonsoft.Json;

namespace AllocationStatementsApi.Services.Implementations.IFileMetadata.Models
{
    /// <summary>
    /// The funding stream of a allocation statement.
    /// </summary>
    public class FundingStream : IFundingStream
    {
        /// <summary>
        /// The name of the funding stream.
        /// </summary>
        [JsonProperty(PropertyName = "name")]
        [BsonElement("name")]
        public string Name { get; set; }

        /// <summary>
        /// The baseline of the funding stream.
        /// </summary>
        [JsonProperty(PropertyName = "baselineAmount")]
        [BsonElement("baselineAmount")]
        public double? BaselineAmount { get; set; }

        /// <summary>
        /// The financial envelopes of the funding stream.
        /// </summary>
        [JsonProperty(PropertyName = "envelopes"), JsonConverter(typeof(ConcreteTypeConverter<IEnumerable<FinancialEnvelope>>))]
        [BsonElement("envelopes")]
        public IEnumerable<IFinancialEnvelope> Envelopes { get; set; }

        /// <summary>
        /// The lines of the of the funding statement.
        /// </summary>
        [JsonProperty(PropertyName = "lines"), JsonConverter(typeof(ConcreteTypeConverter<IEnumerable<Line>>))]
        [BsonElement("lines")]
        public IEnumerable<ILine> Lines { get; set; }

        /// <summary>
        /// The total amount of the funding stream.
        /// </summary>
        [JsonProperty(PropertyName = "totalAmount")]
        [BsonElement("totalAmount")]
        public double? TotalAmount { get; set; }
    }
}