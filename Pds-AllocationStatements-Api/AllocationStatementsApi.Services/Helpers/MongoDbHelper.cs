using AllocationStatementsApi.Services.Configuration;
using AllocationStatementsApi.Services.Implementations.IFileMetadata;
using AllocationStatementsApi.Services.Implementations.IFileMetadata.Models;
using AllocationStatementsApi.Services.Interfaces.IFileMetadata.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;
using Pds.Core.Logging;
using System.Text.RegularExpressions;

namespace AllocationStatementsApi.Services.Helpers
{
    /// <summary>
    /// MongoDbRepository Helper class.
    /// </summary>
    public static class MongoDbHelper
    {
        /// <summary>
        /// Get an instance of MongoDbRepository.
        /// </summary>
        /// <param name="services">The <see cref="IServiceCollection"/> to add the feature's services to.</param>
        /// <param name="configuration">The configuration.</param>
        /// <returns>A MongoDbRepository.</returns>
        public static MongoDbRepository GetMongoDbRepository(this IServiceCollection services, IConfiguration configuration)
        {
            //The below error confirms that the item type inside the collection is actually an interface (Models.IFundingStream), not a concrete class, so MongoDB doesn't know which concrete class (e.g., FundingStream) to instantiate for each item in the list.
            //An error occurred while deserializing the FundingStreams property of class AllocationStatementsApi.Services.Implementations.IFileMetadata.Models.Type:
            //Unable to determine actual type of object to deserialize for interface type AllocationStatementsApi.Services.Implementations.IFileMetadata.Models.FundingStream.
            //To fix this, tell the MongoDB C# Driver to map IFundingStream to FundingStream globally.

            BsonSerializer.RegisterSerializer(typeof(IFundingStream), new ImpliedImplementationInterfaceSerializer<IFundingStream, FundingStream>());
            BsonSerializer.RegisterSerializer(typeof(ILine), new ImpliedImplementationInterfaceSerializer<ILine, Line>());
            BsonSerializer.RegisterSerializer(typeof(ITypeHistory), new ImpliedImplementationInterfaceSerializer<ITypeHistory, TypeHistory>());
            BsonSerializer.RegisterSerializer(typeof(ITypeHistoryUser), new ImpliedImplementationInterfaceSerializer<ITypeHistoryUser, TypeHistoryUser>());
            BsonSerializer.RegisterSerializer(typeof(IFinancialEnvelope), new ImpliedImplementationInterfaceSerializer<IFinancialEnvelope, FinancialEnvelope>());

            // All C# models ignore unknown/system fields (_ts, _self, _etag, _attachments, _rid) do not exist in MongoDB.
            // Must run BEFORE initializing the MongoClient or accessing any collections
            var pack = new ConventionPack
            {
                new IgnoreExtraElementsConvention(true)
            };
            ConventionRegistry.Register("IgnoreAllExtraElements", pack, t => true);

            var allocationsMongoDBConfig = new AllocationsMongoDbConfiguration();

            configuration.GetSection("AllocationsMongoDb").Bind(allocationsMongoDBConfig);

            var sp = services.BuildServiceProvider();
            var logger = sp.GetService<ILoggerAdapter<MongoDbRepository>>()!;

            return new MongoDbRepository(
                allocationsMongoDBConfig.DatabaseName,
                allocationsMongoDBConfig.CollectionName,
                allocationsMongoDBConfig.ConnectionString,
                logger);
        }
    }
}