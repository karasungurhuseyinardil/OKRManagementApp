using System.Text.Json.Serialization;

namespace OkrManagement.ViewModel.AuditLog
{
    public class AuditLogViewModel
    {
        public int Id { get; set; }
        public int? ActorUserId { get; set; }
        public string? ActorEmail { get; set; }
        public int Action { get; set; }
        public string ActionName { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public int? EntityId { get; set; }
        public string Summary { get; set; } = string.Empty;

        /// <summary>The stored key and values behind the summary, worded on read.</summary>
        [JsonIgnore]
        public string? SummaryKey { get; set; }

        [JsonIgnore]
        public string? SummaryArgs { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
