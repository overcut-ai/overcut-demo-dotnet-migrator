using System.Collections.Generic;
using LegacyTaskApp.Data.Entities;
using Microsoft.Extensions.Configuration;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.IdGenerators;
using MongoDB.Driver;

namespace LegacyTaskApp.Data.Context
{
    public class MongoDbContext
    {
        private readonly IMongoDatabase _database;

        public MongoDbContext(IConfiguration configuration)
        {
            // Pitfall: connection string read from appsettings — no secrets management
            var connectionString = configuration["MongoDb:ConnectionString"];
            var databaseName     = configuration["MongoDb:DatabaseName"];

            // Pitfall: BsonClassMap static registration — deprecated in MongoDB.Driver 3.x (Req 9.2)
            if (!BsonClassMap.IsClassMapRegistered(typeof(AuditEntry)))
            {
                BsonClassMap.RegisterClassMap<AuditEntry>(cm =>
                {
                    cm.AutoMap();
                    cm.MapIdMember(a => a.Id).SetIdGenerator(ObjectIdGenerator.Instance);
                    cm.MapMember(a => a.Timestamp).SetElementName("timestamp");
                    cm.MapMember(a => a.Action).SetElementName("action");
                });
            }

            var client = new MongoClient(connectionString);
            _database  = client.GetDatabase(databaseName);
        }

        // Pitfall: IMongoCollection<T> from Driver 2.x — API surface changed in 3.x (Req 9.1)
        public IMongoCollection<AuditEntry> AuditEntries =>
            _database.GetCollection<AuditEntry>("audit_log");

        // Pitfall: Find(FilterDefinition<T>) — overload resolution changed in Driver 3.x (Req 9.3)
        public IEnumerable<AuditEntry> GetAuditLog(string userId)
        {
            var filter = Builders<AuditEntry>.Filter.Eq(a => a.UserId, userId);
            return AuditEntries
                .Find(filter)
                .SortByDescending(a => a.Timestamp)
                .Limit(100)
                .ToList();
        }
    }
}
