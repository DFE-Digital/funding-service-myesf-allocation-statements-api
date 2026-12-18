using AllocationStatementsApi.Services.Enums;
using AllocationStatementsApi.Services.Implementations.IFileMetadata.Models;
using AllocationStatementsApi.Services.Interfaces;
using AllocationStatementsApi.Services.Interfaces.IFileMetadata.Models;
using Microsoft.Azure.Cosmos.Serialization.HybridRow;
using MongoDB.Driver;
using Pds.Core.Logging;
using System.Globalization;
using Type = AllocationStatementsApi.Services.Implementations.IFileMetadata.Models.Type;

namespace AllocationStatementsApi.Services.Implementations.IFileMetadata
{
    /// <summary>
    /// An implementation of IAllocationRepository that uses MongoDbRepository as the 'database'.
    /// </summary>
    public class MongoDbRepository : IAllocationRepository
    {
        private readonly ILoggerAdapter<MongoDbRepository> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="MongoDbRepository"/> class.
        /// Creates a service to store and read metadata info from an Azure MongoDbRepository.
        /// </summary>
        /// <param name="databaseName">The name of the DB MongoDBRepository.</param>
        /// <param name="collectionName">The collection we wish to use.</param>
        /// <param name="connectionstring">The connection string.</param>
        /// <param name="logger">The logger.</param>
        public MongoDbRepository(
                                  string databaseName,
                                  string collectionName,
                                  string connectionstring,
                                  ILoggerAdapter<MongoDbRepository> logger)
        {
            DatabaseName = databaseName;
            CollectionName = collectionName;
            ConnectionString = connectionstring;
            _logger = logger;
        }

        #region Private properties

        /// <summary>
        /// Gets or sets the name of the DB MongoDBRepository.
        /// </summary>
        private string DatabaseName { get; set; }

        /// <summary>
        /// Gets or sets the collection we wish to use.
        /// </summary>
        private string CollectionName { get; set; }

        /// <summary>
        /// Gets or sets the Connection String.
        /// </summary>
        private string ConnectionString { get; set; }       

        /// <summary>
        /// The document client.
        /// </summary>
        private MongoClient _client = null!;

        /// <summary>
        /// The document database.
        /// </summary>
        private IMongoDatabase Database => Client.GetDatabase(DatabaseName);

        /// <summary>
        /// Gets the DB Collection.
        /// </summary>
        private IMongoCollection<Type> Collection => Database.GetCollection<Type>(CollectionName);

        private MongoClient Client
        {
            get
            {
                if (_client == null)
                {
                    _client = new MongoClient(ConnectionString);
                    return _client;
                }

                return _client;
            }
        }

        #endregion Private properties

        #region Public Methods

        /// <summary>
        /// Gets the allocation statement by identifier.
        /// </summary>
        /// <param name="id">The identifier. </param>
        /// <param name="ukprn">The ukprn. </param>
        /// <returns>Returns back the allocation.</returns>
        public async Task<List<IType>> GetAllocationStatementById(string id, string ukprn)
        {
            try
            {
                var results = await Collection.Find(c => c.UKPRN == ukprn && c.Id == id).ToListAsync();

                return results.Cast<IType>().ToList();

            }
            catch (MongoException exception)
            {
                throw exception;
            }
        }

        /// <summary>
        /// Gets the allocation statements by ukprn.
        /// </summary>
        /// <param name="ukprn">The ukprn. </param>
        /// <returns>Returns back the allocations.</returns>
        public async Task<List<IType>> GetAllocationStatementsByUkprn(string ukprn)
        {
            try
            {
                var results = await Collection.Find(c => c.UKPRN == ukprn).ToListAsync();

                return results.Cast<IType>().ToList();
            }
            catch (MongoException exception)
            {
                throw exception;
            }
        }

        /// <summary>
        /// Gets back if the allocation statement exists for a given ukprn.
        /// </summary>
        /// <param name="ukprn">The ukprn. </param>
        /// <returns>Returns true if allocation exists for ukprn.</returns>
        public async Task<bool> GetAllocationStatementsExistsByUkprn(string ukprn)
        {
            try
            {
                var results = await Collection.CountDocumentsAsync(c => c.UKPRN == ukprn);

                return results > 0;
            }
            catch (MongoException exception)
            {
                throw exception;
            }
        }

        /// <summary>
        /// Gets the allocation statement not read for a ukprn.
        /// </summary>
        /// <param name="ukprn">The ukprn. </param>
        /// <returns>Returns back the allocations not read by a ukprn.</returns>
        public async Task<int> GetAllocationStatementsNotReadByUkprn(string ukprn, string principal)
        {
            try
            {
                var count = await Collection.CountDocumentsAsync(c => c.UKPRN == ukprn && !c.History.Any(h =>
                                        h.Action == FileAction.ViewedInDetail &&
                                        h.User.Principle == principal));

                return (int)count;
            }
            catch (MongoException exception)
            {
                throw exception;
            }
        }

        /// <summary>
        /// Gets the count of allocation statements within a date range.
        /// </summary>
        /// <param name="dateFrom">The date to begin search. </param>
        /// <param name="dateTo">The date to end search. </param>
        /// <returns>Returns back the allocations not read by a ukprn.</returns>
        public Task<int> GetAllocationStatementCountByCreatedAtDateRange(string dateFrom, string dateTo)
        {
            try
            {
                return GetAllocationStatementCountByCreatedAtDateRange_Execute(dateFrom, dateTo);
            }
            catch
            {
                throw;
            }
        }

        /// <summary>
        /// Sets the allocation statement as read by identifier.
        /// </summary>
        /// <param name="id">The identifier. </param>
        /// <param name="ukprn">The ukprn. </param>
        public async Task SetAllocationAsReadById(string id, string ukprn, string principleId)
        {
            try
            {
                await SetAllocationStatementAsReadById_Execute(id, ukprn, principleId);
                _logger.LogInformation($"Set allocation successfully to Read - id: {id}, UKPRN: {ukprn}, principleId: {principleId}");
            }
            catch (MongoException exception)
            {   
                _logger.LogError($"[[{nameof(SetAllocationAsReadById)}] Allocation not found - id: {id}, UKPRN: {ukprn}.");

                throw exception;
            }
        }

        /// <summary>
        /// Gets current allocation statement by type and year.
        /// </summary>
        /// <param name="type">The allocation type.</param>
        /// <param name="ukprn">The ukprn of the allocation statement.</param>
        /// <param name="year">The year of the allocation statement.</param>
        /// <returns>A <see cref="Task{IType}>"/> an asynchronous operation with a result of <see cref="IType"/>.</returns>
        public async Task<IType> GetCurrentAllocationStatementByTypeAndYear(string type, string ukprn, int year)
        {
            try
            {
                return await Collection
                               .Find(c => c.UKPRN == ukprn && c.Name == type && c.Year == year)
                               .SortByDescending(c => c.Version)
                               .FirstOrDefaultAsync();
            }
            catch (MongoException exception)
            {
                throw exception;
            }
        }

        /// <summary>
        /// Clears down all allocation statements and history in cosmos db.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task RemoveAllAllocationStatements()
        {
            try
            {
                var filter = Builders<Type>.Filter.Exists(c => c.UKPRN, true);
                await Collection.DeleteManyAsync(filter);
            }
            catch (MongoException exception)
            {
                throw exception;
            }
        }

        /// <summary>
        /// Clears down all allocation statements and history in cosmos db for a specific provider.
        /// </summary>
        /// <param name="ukprn">The UKPRN of the provider.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task RemoveAllAllocationStatements(string ukprn)
        {
            try
            {
                await Collection.DeleteManyAsync(c => c.UKPRN == ukprn);
            }
            catch (MongoException exception)
            {
                throw exception;
            }
        }

        #endregion

        #region Clean up unused methods

        /// <summary>
        /// Changes the Throughput of the Cosmos Repository.
        /// </summary>
        /// <param name="rus">The rus.</param>
        /// <returns>A <see cref="Task{bool}"/> representing the asynchronous operation.</returns>
        public async Task<bool> ChangeThroughput(int rus)
        {
            return true;
        }

        /// <summary>
        /// Gets the current throughput of the Cosmos repository.
        /// </summary>
        /// <returns>A <see cref="Task{int}"/> representing the asynchronous operation.</returns>
        public async Task<int?> GetCurrentThroughput()
        {
            return null;
        }

        /// <summary>
        /// Adds allocation statement.
        /// </summary>
        /// <param name="type">The allocation at type level.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task AddAllocationStatement(IType type)
        {           
            return;
        }

        #endregion

        #region Helpers       

        private async Task<int> GetAllocationStatementCountByCreatedAtDateRange_Execute(string dateFrom, string dateTo)
        {
            var fromUtc = DateTime.Parse(dateFrom, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
            var toUtc = DateTime.Parse(dateTo, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);

            var count = await Collection.CountDocumentsAsync(c =>
                            c.History.First().ActionDateTimeUtc >= fromUtc &&
                            c.History.First().ActionDateTimeUtc < toUtc);

            return (int)count;
        }

        private async Task SetAllocationStatementAsReadById_Execute(string id, string ukprn, string principleId)
        {

            var builder = Builders<Type>.Filter;

            var filter = builder.And(builder.Eq(c => c.UKPRN, ukprn.ToString()), builder.Eq(c => c.Id, id));

            var historyEntry = new TypeHistory
            {
                Action = FileAction.ViewedInDetail,
                User = new TypeHistoryUser { Principle = principleId },
                ActionDateTimeUtc = DateTime.UtcNow
            };

            var update = Builders<Type>.Update.Push(c => c.History, historyEntry);

            var result = await Collection.UpdateManyAsync(filter, update);

            if (result.MatchedCount == 0)
            {
                throw new Exception("Allocation not found.");
            }
        }

        #endregion Helpers
    }
}