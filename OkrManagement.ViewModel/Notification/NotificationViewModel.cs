using System.Text.Json.Serialization;

namespace OkrManagement.ViewModel.Notification
{
    public class NotificationViewModel
    {
        public int Id { get; set; }
        public int Type { get; set; }

        /// <summary>What the reader sees, already worded in their language.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// How the message is worded. Read from the row and used to fill
        /// <see cref="Message"/>; the client is given the sentence, not the key.
        /// </summary>
        [JsonIgnore]
        public string? MessageKey { get; set; }

        [JsonIgnore]
        public string? MessageArgs { get; set; }
        public string? Link { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
