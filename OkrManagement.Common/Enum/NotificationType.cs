namespace OkrManagement.Common.Enum
{
    /// <summary>
    /// What produced a notification. Stored as an int, so existing values must
    /// keep their numbers; add new ones at the end.
    /// </summary>
    public enum NotificationType
    {
        /// <summary>Someone offered the recipient a key result.</summary>
        SuggestionReceived = 1,

        /// <summary>The recipient's suggestion was accepted by the person it was sent to.</summary>
        SuggestionApproved = 2,

        /// <summary>The recipient's suggestion was rejected.</summary>
        SuggestionDeclined = 3,

        /// <summary>A key result the recipient owns is close to its target date.</summary>
        KeyResultDueSoon = 4
    }
}
