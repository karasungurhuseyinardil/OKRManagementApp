namespace OkrManagement.Business.Constants
{
    /// <summary>
    /// Message keys for the validators. Same idea as Messages: a rule states
    /// a key, MessageCatalog says what it means in each language, and the API
    /// renders it for whoever asked.
    /// </summary>
    public static class ValidationMessages
    {
        public const string CompanyObjectiveIdPositive = "CompanyObjectiveIdPositive";
        public const string ContentMax1000 = "ContentMax1000";
        public const string ContentMax500 = "ContentMax500";
        public const string ContentRequired = "ContentRequired";
        public const string CreatedUserIdPositive = "CreatedUserIdPositive";
        public const string CurrentPasswordRequired = "CurrentPasswordRequired";
        public const string EmailInvalid = "EmailInvalid";
        public const string EmailMaxLength = "EmailMaxLength";
        public const string EmailRequired = "EmailRequired";
        public const string EndDateAfterStart = "EndDateAfterStart";
        public const string EndDateRequired = "EndDateRequired";
        public const string KeyResultIdRequired = "KeyResultIdRequired";
        public const string NameLength = "NameLength";
        public const string NameRequired = "NameRequired";
        public const string NewPasswordMinLength = "NewPasswordMinLength";
        public const string NewPasswordMustDiffer = "NewPasswordMustDiffer";
        public const string NewPasswordRequired = "NewPasswordRequired";
        public const string ObjectiveIdPositive = "ObjectiveIdPositive";
        public const string PasswordMinLength = "PasswordMinLength";
        public const string PasswordRequired = "PasswordRequired";
        public const string PeriodNameMaxLength = "PeriodNameMaxLength";
        public const string PersonNameMaxLength = "PersonNameMaxLength";
        public const string PersonNameRequired = "PersonNameRequired";
        public const string PeriodNameRequired = "PeriodNameRequired";
        public const string PeriodsMustDiffer = "PeriodsMustDiffer";
        public const string ResetTokenRequired = "ResetTokenRequired";
        public const string MeasureTargetEqualsStart = "MeasureTargetEqualsStart";
        public const string MeasureTargetRequired = "MeasureTargetRequired";
        public const string MeasureValueRange = "MeasureValueRange";
        public const string ProgressRange = "ProgressRange";
        public const string UnitMaxLength = "UnitMaxLength";
        public const string ReceiverIdsPositive = "ReceiverIdsPositive";
        public const string ReceiversRequired = "ReceiversRequired";
        public const string RoleIdPositive = "RoleIdPositive";
        public const string SenderIdPositive = "SenderIdPositive";
        public const string SourcePeriodRequired = "SourcePeriodRequired";
        public const string StartDateRequired = "StartDateRequired";
        public const string StatusIdPositive = "StatusIdPositive";
        public const string StatusInvalid = "StatusInvalid";
        public const string StatusValueInvalid = "StatusValueInvalid";
        public const string TargetDateInFuture = "TargetDateInFuture";
        public const string TargetPeriodRequired = "TargetPeriodRequired";
        public const string TargetRateRange = "TargetRateRange";
        public const string TargetRateRequired = "TargetRateRequired";
        public const string TitleLengthFrom3 = "TitleLengthFrom3";
        public const string TitleMaxLength = "TitleMaxLength";
        public const string TitleRequired = "TitleRequired";
        public const string UpdatedUserIdRequired = "UpdatedUserIdRequired";
        public const string WeightAtMost100 = "WeightAtMost100";
        public const string WeightPositive = "WeightPositive";
        public const string WeightRange = "WeightRange";
    }
}
