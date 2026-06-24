using System;
using MongoDB.Bson;

namespace LegacyTaskApp.Data.Entities
{
    // Req 9.4: MongoDB audit log document
    public class AuditEntry
    {
        public ObjectId Id { get; set; }
        public string UserId { get; set; }
        public string Action { get; set; }       // "Create", "Update", "Delete"
        public string EntityType { get; set; }
        public int EntityId { get; set; }
        public string Payload { get; set; }      // JSON snapshot
        public DateTime Timestamp { get; set; }
    }
}
