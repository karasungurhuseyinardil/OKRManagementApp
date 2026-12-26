namespace OkrManagement.Business.Constants
{
    /// <summary>
    /// Message keys, not sentences. Every one of these has a Turkish and an
    /// English wording in MessageCatalog, and the API renders it in whichever
    /// language the request asked for - so a manager can say what happened
    /// without knowing who is reading.
    /// </summary>
    public static class Messages
    {
        //HATA MESAJLARI

        public const string UserAuthenticated = "UserAuthenticated";
        public const string UserAuthenticationFailed = "UserAuthenticationFailed";
        public const string UserNotFound = "UserNotFound";
        public const string UserDbNotFound = "UserDbNotFound";
        public const string GeneralException = "GeneralException";

        /// <summary>Caller is authenticated but does not own the record and is not elevated.</summary>
        public const string NotAuthorized = "NotAuthorized";

        /// <summary>Summary shown above the field errors of a refused request.</summary>
        public const string ValidationFailed = "ValidationFailed";

        public const string CurrentPasswordWrong = "CurrentPasswordWrong";
        public const string PasswordChanged = "PasswordChanged";
        public const string PasswordChangeFailed = "PasswordChangeFailed";

        public const string NotificationsListed = "NotificationsListed";
        public const string NotificationsFailedListed = "NotificationsFailedListed";
        public const string NotificationNotFound = "NotificationNotFound";
        public const string NotificationRead = "NotificationRead";

        public const string AuditLogsListed = "AuditLogsListed";
        public const string AuditLogsFailedListed = "AuditLogsFailedListed";

        public const string ReportGenerated = "ReportGenerated";
        public const string ReportFailed = "ReportFailed";

        public const string DashboardGenerated = "DashboardGenerated";
        public const string DashboardFailed = "DashboardFailed";
        public const string DashboardScopeInvalid = "DashboardScopeInvalid";
        public const string DashboardBreakdownInvalid = "DashboardBreakdownInvalid";
        public const string DashboardDepartmentRequired = "DashboardDepartmentRequired";
        public const string DashboardUnassignedDepartment = "DashboardUnassignedDepartment";

        // The exported file is read by a person too, so its header row and its
        // total line follow the language the export was asked for.
        public const string CsvPeriod = "CsvPeriod";
        public const string CsvStart = "CsvStart";
        public const string CsvEnd = "CsvEnd";
        public const string CsvDepartment = "CsvDepartment";
        public const string CsvPeople = "CsvPeople";
        public const string CsvObjectives = "CsvObjectives";
        public const string CsvCompleted = "CsvCompleted";
        public const string CsvAtRisk = "CsvAtRisk";
        public const string CsvCancelled = "CsvCancelled";
        public const string CsvAverageProgress = "CsvAverageProgress";
        public const string CsvTotal = "CsvTotal";

        public const string RefreshTokenInvalid = "RefreshTokenInvalid";
        public const string LoggedOut = "LoggedOut";

        public const string PasswordReset = "PasswordReset";
        public const string PasswordResetFailed = "PasswordResetFailed";
        public const string MustChangePasswordFirst = "MustChangePasswordFirst";
        public const string PasswordResetRequested = "PasswordResetRequested";
        public const string PasswordResetLinkInvalid = "PasswordResetLinkInvalid";
        public const string PasswordResetCompleted = "PasswordResetCompleted";
        public const string PasswordResetEmailSubject = "PasswordResetEmailSubject";
        public const string PasswordResetEmailBody = "PasswordResetEmailBody";
        public const string InviteEmailSubject = "InviteEmailSubject";
        public const string InviteEmailBody = "InviteEmailBody";
        public const string TooManyRequests = "TooManyRequests";
        public const string TooManySignInAttempts = "TooManySignInAttempts";
        public const string DatabaseUnavailable = "DatabaseUnavailable";
        public const string ManagerInvalid = "ManagerInvalid";
        public const string DepartmentInvalid = "DepartmentInvalid";

        public const string UsersImported = "UsersImported";
        public const string UsersImportChecked = "UsersImportChecked";
        public const string UsersImportHasErrors = "UsersImportHasErrors";
        public const string UsersImportFailed = "UsersImportFailed";
        public const string ImportFileInvalid = "ImportFileInvalid";
        public const string ImportNoRows = "ImportNoRows";
        public const string ImportTooManyRows = "ImportTooManyRows";
        public const string ImportColumnMissing = "ImportColumnMissing";
        public const string ImportValueRequired = "ImportValueRequired";
        public const string ImportValueTooLong = "ImportValueTooLong";
        public const string ImportEmailInvalid = "ImportEmailInvalid";
        public const string ImportEmailRepeated = "ImportEmailRepeated";
        public const string ImportDepartmentUnknown = "ImportDepartmentUnknown";
        public const string ImportHeadValueInvalid = "ImportHeadValueInvalid";
        public const string InviteQueued = "InviteQueued";
        public const string InviteUserInactive = "InviteUserInactive";
        public const string ImportHeadNeedsDepartment = "ImportHeadNeedsDepartment";
        public const string ImportHeadRepeated = "ImportHeadRepeated";
        public const string ImportHeadNotAllowed = "ImportHeadNotAllowed";
        public const string ImportRoleUnknown = "ImportRoleUnknown";
        public const string ImportRoleNotAllowed = "ImportRoleNotAllowed";
        public const string ImportManagerSelf = "ImportManagerSelf";
        public const string ImportManagerUnknown = "ImportManagerUnknown";
        public const string ImportManagerLoop = "ImportManagerLoop";
        public const string ImportDateInvalid = "ImportDateInvalid";

        public const string CompaniesListed = "CompaniesListed";
        public const string CompanyAdded = "CompanyAdded";
        public const string CompanyUpdated = "CompanyUpdated";
        public const string CompanyNotFound = "CompanyNotFound";
        public const string CompanyNameInvalid = "CompanyNameInvalid";
        public const string CompanyNameTaken = "CompanyNameTaken";
        public const string CompanySaveFailed = "CompanySaveFailed";
        public const string DefaultCompanyCannotBeDeactivated = "DefaultCompanyCannotBeDeactivated";

        public const string DepartmentAdded = "DepartmentAdded";
        public const string DepartmentsListed = "DepartmentsListed";
        public const string DepartmentListed = "DepartmentListed";
        public const string DepartmentDeleted = "DepartmentDeleted";
        public const string DepartmentUpdated = "DepartmentUpdated";
        public const string DepartmentNotFound = "DepartmentNotFound";
        public const string DepartmentIdFetched = "DepartmentIdFetched";

        /// <summary>Takes the number of users still in the department.</summary>
        public const string DepartmentHasActiveUsers = "DepartmentHasActiveUsers";
        public const string DepartmentManagerSet = "DepartmentManagerSet";
        public const string DepartmentManagerCleared = "DepartmentManagerCleared";
        public const string DepartmentManagerSetNeedsRole = "DepartmentManagerSetNeedsRole";
        public const string DepartmentManagerInvalid = "DepartmentManagerInvalid";

        public const string PeriodsListed = "PeriodsListed";
        public const string PeriodsFailedListed = "PeriodsFailedListed";
        public const string PeriodAdded = "PeriodAdded";
        public const string PeriodFailedAdded = "PeriodFailedAdded";
        public const string PeriodUpdated = "PeriodUpdated";
        public const string PeriodFailedUpdated = "PeriodFailedUpdated";
        public const string PeriodDeleted = "PeriodDeleted";
        public const string PeriodFailedDeleted = "PeriodFailedDeleted";
        public const string PeriodNotFound = "PeriodNotFound";
        public const string PeriodNameTaken = "PeriodNameTaken";
        public const string PeriodDatesInvalid = "PeriodDatesInvalid";
        public const string PeriodCurrentNotFound = "PeriodCurrentNotFound";
        public const string PeriodCurrentChanged = "PeriodCurrentChanged";
        public const string PeriodCurrentNotDeletable = "PeriodCurrentNotDeletable";
        public const string PeriodClosed = "PeriodClosed";
        public const string PeriodReopened = "PeriodReopened";
        public const string PeriodCurrentNotClosable = "PeriodCurrentNotClosable";
        public const string PeriodIsClosed = "PeriodIsClosed";

        public const string UserAdded = "UserAdded";
        public const string UserAddedFailed = "UserAddedFailed";
        public const string UsersListed = "UsersListed";
        public const string UserListed = "UserListed";
        public const string UserListedFailed = "UserListedFailed";
        public const string UserDeactivated = "UserDeactivated";
        public const string UserDeactivationFailed = "UserDeactivationFailed";
        public const string UserUpdated = "UserUpdated";
        public const string UserUpdatedFailed = "UserUpdatedFailed";

        public const string StatusesListed = "StatusesListed";

        public const string CompanyObjectiveSuccessAdded = "CompanyObjectiveSuccessAdded";
        public const string CompanyObjectiveFailedAdded = "CompanyObjectiveFailedAdded";
        public const string CompanyObjectivesListed = "CompanyObjectivesListed";
        public const string CompanyObjectivesFailedListed = "CompanyObjectivesFailedListed";
        public const string CompanyObjectiveSuccessDeleted = "CompanyObjectiveSuccessDeleted";
        public const string CompanyObjectiveFailedDeleted = "CompanyObjectiveFailedDeleted";
        public const string CompanyObjectiveSuccessUpdated = "CompanyObjectiveSuccessUpdated";
        public const string CompanyObjectiveFailedUpdated = "CompanyObjectiveFailedUpdated";
        public const string CompanyObjectiveNotFound = "CompanyObjectiveNotFound";
        public const string CompanyObjectiveInOtherPeriod = "CompanyObjectiveInOtherPeriod";

        public const string KeyResultSuccessAdded = "KeyResultSuccessAdded";
        public const string KeyResultFailedAdded = "KeyResultFailedAdded";
        public const string KeyResultListed = "KeyResultListed";
        public const string KeyResultFailedListed = "KeyResultFailedListed";
        public const string KeyResultSuccessDeleted = "KeyResultSuccessDeleted";
        public const string KeyResultFailedDeleted = "KeyResultFailedDeleted";
        public const string KeyResultSuccessUpdated = "KeyResultSuccessUpdated";
        public const string KeyResultFailedUpdated = "KeyResultFailedUpdated";
        public const string KeyResultNotFound = "KeyResultNotFound";
        public const string KeyResultProgressDerived = "KeyResultProgressDerived";
        public const string KeyResultProgressMoved = "KeyResultProgressMoved";
        public const string DemoUnavailable = "DemoUnavailable";
        public const string KeyResultMeasureChanged = "KeyResultMeasureChanged";
        public const string KeyResultNeedsValue = "KeyResultNeedsValue";
        public const string KeyResultNotMeasured = "KeyResultNotMeasured";

        public const string ObjectiveAddedRole = "ObjectiveAddedRole";
        public const string ObjectiveAddedSuccess = "ObjectiveAddedSuccess";
        public const string ObjectiveAddedFailed = "ObjectiveAddedFailed";
        public const string ObjectiveDeletedSuccess = "ObjectiveDeletedSuccess";
        public const string ObjectiveDeletedFailed = "ObjectiveDeletedFailed";
        public const string ObjectiveListedFailed = "ObjectiveListedFailed";
        public const string ObjectiveListedSuccess = "ObjectiveListedSuccess";
        public const string ObjectiveUpdatedSuccess = "ObjectiveUpdatedSuccess";
        public const string ObjectiveUpdatedFailed = "ObjectiveUpdatedFailed";
        public const string ObjectiveNotFound = "ObjectiveNotFound";
        public const string ObjectivesListedSuccess = "ObjectivesListedSuccess";
        public const string ObjectivesListedFailed = "ObjectivesListedFailed";
        public const string ObjectivesCarriedOver = "ObjectivesCarriedOver";
        public const string ObjectivesCarryOverFailed = "ObjectivesCarryOverFailed";
        public const string CarryOverSamePeriod = "CarryOverSamePeriod";

        public const string SuggestionSuccess = "SuggestionSuccess";
        public const string SuggestionNotFound = "SuggestionNotFound";
        public const string SuggestionError = "SuggestionError";
        public const string SuggestionNotYourKeyResult = "SuggestionNotYourKeyResult";
        public const string SuggestionNoReceivers = "SuggestionNoReceivers";
        public const string SuggestionAlreadyAccepted = "SuggestionAlreadyAccepted";

        public const string OkrObjectiveTransactionSuccess = "OkrObjectiveTransactionSuccess";
        public const string OkrObjectiveTransactionFailed = "OkrObjectiveTransactionFailed";
        public const string OkrObjectiveTransactionNotFound = "OkrObjectiveTransactionNotFound";

        public const string ManagerNotFound = "ManagerNotFound";
        public const string ManagerInformationRetrievedSuccessfully = "ManagerInformationRetrievedSuccessfully";
        public const string ErrorRetrievingManager = "ErrorRetrievingManager";

        public const string RoleNotFound = "RoleNotFound";
        public const string RoleUpdateFailed = "RoleUpdateFailed";
        public const string RoleUpdateSuccess = "RoleUpdateSuccess";
        public const string UserRoleNotFound = "UserRoleNotFound";
        public const string RolesListed = "RolesListed";
        // Said in one place each, and formerly written straight into the result.
        public const string DepartmentAddFailed = "DepartmentAddFailed";
        public const string DepartmentUpdateFailed = "DepartmentUpdateFailed";
        public const string DepartmentDeleteFailed = "DepartmentDeleteFailed";
        public const string RoleDeactivatedInsteadOfDeleted = "RoleDeactivatedInsteadOfDeleted";
        public const string RoleHardDeleted = "RoleHardDeleted";
        public const string RoleCreated = "RoleCreated";
        public const string RoleAssigned = "RoleAssigned";
        public const string RoleAssignFailed = "RoleAssignFailed";
        public const string RoleAlreadyAssigned = "RoleAlreadyAssigned";
        public const string RoleRemoved = "RoleRemoved";
        public const string RoleRemoveFailed = "RoleRemoveFailed";
        public const string RoleNotAssigned = "RoleNotAssigned";
        public const string AccountInactive = "AccountInactive";
        public const string UnexpectedError = "UnexpectedError";
        public const string StatusesFailedListed = "StatusesFailedListed";
        public const string SuggestionReceiversMissing = "SuggestionReceiversMissing";
        public const string EmailAlreadyRegistered = "EmailAlreadyRegistered";
        public const string EmailTakenByAnotherUser = "EmailTakenByAnotherUser";
        public const string UserDeleted = "UserDeleted";
        public const string UserDeleteFailed = "UserDeleteFailed";


        /// <summary>Takes the role's name.</summary>
        public const string SystemRoleNotDeletable = "SystemRoleNotDeletable";

        public const string KeyResultTransactionSuccessAdded = "KeyResultTransactionSuccessAdded";
        public const string KeyResultTransactionFailedAdded = "KeyResultTransactionFailedAdded";
        public const string KeyResultTransactionsListed = "KeyResultTransactionsListed";
        public const string KeyResultTransactionsFailedListed = "KeyResultTransactionsFailedListed";
    }
}