namespace AllocationStatementsApi.Services.Configuration
{
    /// <summary>
    /// The Allocations MongoDb repository configuration.
    /// </summary>
    public class AllocationsMongoDbConfiguration
    {
        /// <summary>
        /// Gets or sets the connection string.
        /// </summary>
        public string ConnectionString { get; set; }

        /// <summary>
        /// Gets or sets the database name.
        /// </summary>
        public string DatabaseName { get; set; }

        /// <summary>
        /// Gets or sets the collection name.
        /// </summary>
        public string CollectionName { get; set; }
    }
}