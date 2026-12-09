namespace OkrManagement.Business.Constants
{
    /// <summary>
    /// Keys for what the audit log and the notification box say. Both keep rows
    /// that outlive the request that wrote them, so a row stores the key and its
    /// values and is worded when someone reads it.
    /// </summary>
    public static class AuditMessages
    {
        // What the action column says.
        public const string ActionUserCreated = "ActionUserCreated";
        public const string ActionUserUpdated = "ActionUserUpdated";
        public const string ActionUserDeactivated = "ActionUserDeactivated";
        public const string ActionUserReactivated = "ActionUserReactivated";
        public const string ActionUserDeleted = "ActionUserDeleted";
        public const string ActionRoleAssigned = "ActionRoleAssigned";
        public const string ActionRoleRemoved = "ActionRoleRemoved";
        public const string ActionRoleCreated = "ActionRoleCreated";
        public const string ActionRoleUpdated = "ActionRoleUpdated";
        public const string ActionRoleDeleted = "ActionRoleDeleted";
        public const string ActionObjectiveDeleted = "ActionObjectiveDeleted";
        public const string ActionCompanyObjectiveDeleted = "ActionCompanyObjectiveDeleted";
        public const string ActionKeyResultDeleted = "ActionKeyResultDeleted";
        public const string ActionPeriodCurrentChanged = "ActionPeriodCurrentChanged";
        public const string ActionPeriodDeleted = "ActionPeriodDeleted";
        public const string ActionObjectivesCarriedOver = "ActionObjectivesCarriedOver";
        public const string ActionPeriodClosed = "ActionPeriodClosed";
        public const string ActionPeriodReopened = "ActionPeriodReopened";
        public const string ActionPasswordChanged = "ActionPasswordChanged";
        public const string ActionPasswordReset = "ActionPasswordReset";
        public const string ActionPasswordResetByEmail = "ActionPasswordResetByEmail";
        public const string ActionDepartmentManagerChanged = "ActionDepartmentManagerChanged";

        // What happened, in one line. {0} and on are the names and counts.
        public const string SummaryUserCreated = "SummaryUserCreated";
        public const string SummaryUserUpdated = "SummaryUserUpdated";
        public const string SummaryUserDeactivated = "SummaryUserDeactivated";
        public const string SummaryUserReactivated = "SummaryUserReactivated";
        public const string SummaryUserDeleted = "SummaryUserDeleted";
        public const string SummaryRoleAssigned = "SummaryRoleAssigned";
        public const string SummaryRoleRemoved = "SummaryRoleRemoved";
        public const string SummaryRoleCreated = "SummaryRoleCreated";
        public const string SummaryRoleUpdated = "SummaryRoleUpdated";
        public const string SummaryObjectiveDeleted = "SummaryObjectiveDeleted";
        public const string SummaryCompanyObjectiveDeleted = "SummaryCompanyObjectiveDeleted";
        public const string SummaryKeyResultDeleted = "SummaryKeyResultDeleted";
        public const string SummaryPeriodCurrentChanged = "SummaryPeriodCurrentChanged";
        public const string SummaryPeriodClosed = "SummaryPeriodClosed";
        public const string SummaryPeriodReopened = "SummaryPeriodReopened";
        public const string SummaryPeriodDeleted = "SummaryPeriodDeleted";
        public const string SummaryObjectivesCarriedOver = "SummaryObjectivesCarriedOver";
        public const string SummaryCompanyObjectivesCarriedOver = "SummaryCompanyObjectivesCarriedOver";
        public const string SummaryPasswordChanged = "SummaryPasswordChanged";
        public const string SummaryPasswordReset = "SummaryPasswordReset";
        public const string SummaryPasswordResetByEmail = "SummaryPasswordResetByEmail";
        public const string SummaryDepartmentManagerSet = "SummaryDepartmentManagerSet";
        public const string SummaryDepartmentManagerCleared = "SummaryDepartmentManagerCleared";

        // What lands in someone's notification box.
        public const string NotificationSuggestionReceived = "NotificationSuggestionReceived";
        public const string NotificationSuggestionApproved = "NotificationSuggestionApproved";
        public const string NotificationSuggestionDeclined = "NotificationSuggestionDeclined";
        public const string NotificationKeyResultDueSoon = "NotificationKeyResultDueSoon";
    }
}
