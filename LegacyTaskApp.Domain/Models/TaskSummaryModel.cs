using System;
using LegacyTaskApp.Domain.Enums;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace LegacyTaskApp.Domain.Models
{
    // Pitfall: uses Newtonsoft.Json attributes incompatible with System.Text.Json (STJ)
    // STJ ignores [JsonProperty], [JsonIgnore] from Newtonsoft, and has no direct
    // equivalent for [JsonConverter(typeof(StringEnumConverter))]
    public class TaskSummaryModel
    {
        [JsonProperty("task_id")]
        public int Id { get; set; }

        [JsonProperty("task_title")]
        public string Title { get; set; }

        [JsonIgnore]
        public string InternalNote { get; set; }

        [JsonConverter(typeof(StringEnumConverter))]
        public Priority Priority { get; set; }

        [JsonProperty("due_date")]
        public DateTime? DueDate { get; set; }
    }
}
