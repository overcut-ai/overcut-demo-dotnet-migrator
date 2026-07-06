using LegacyTaskApp.Data.Entities;
using Microsoft.Extensions.Configuration;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.IdGenerators;
using MongoDB.Driver;

namespace LegacyTaskApp.Data.Context
{
    public class MongoDbContext
    {
        private static readonly object ClassMapLock = new();
        private readonly IMongoDatabase _database;

        public MongoDbContext(IConfiguration configuration)
        {
            var connectionString = configuration["MongoDb:ConnectionString"];
            var databaseName = configuration["MongoDb:DatabaseName"];

            RegisterClassMaps();

            var client = new MongoClient(connectionString);
            _database = client.GetDatabase(databaseName);
        }

        public IMongoCollection<AuditEntry> AuditEntries =>
            _database.GetCollection<AuditEntry>("audit_log");

        public IEnumerable<AuditEntry> GetAuditLog(string userId)
        {
            var filter = Builders<AuditEntry>.Filter.Eq(a => a.UserId, userId);
            return AuditEntries
                .Find(filter)
                .SortByDescending(a => a.Timestamp)
                .Limit(100)
                .ToList();
        }

        private static void RegisterClassMaps()
        {
            if (BsonClassMap.IsClassMapRegistered(typeof(AuditEntry)))
            {
                return;
            }

            lock (ClassMapLock)
            {
                if (BsonClassMap.IsClassMapRegistered(typeof(AuditEntry)))
                {
                    return;
                }

                BsonClassMap.RegisterClassMap<AuditEntry>(cm =>
                {
                    cm.AutoMap();
                    cm.MapIdMember(a => a.Id).SetIdGenerator(ObjectIdGenerator.Instance);
                    cm.MapMember(a => a.Timestamp).SetElementName("timestamp");
                    cm.MapMember(a => a.Action).SetElementName("action");
                });
            }
        }
    }
}
