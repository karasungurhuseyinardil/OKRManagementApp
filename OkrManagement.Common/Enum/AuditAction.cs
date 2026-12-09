namespace OkrManagement.Common.Enum
{
    /// <summary>
    /// Actions worth keeping a record of: the ones that change who can do what,
    /// or that destroy something. Stored as an int, so existing values must keep
    /// their numbers; add new ones at the end.
    /// </summary>
    public enum AuditAction
    {
        UserCreated = 1,
        UserUpdated = 2,
        UserDeactivated = 3,
        UserReactivated = 4,
        UserDeleted = 5,

        RoleAssigned = 10,
        RoleRemoved = 11,
        RoleCreated = 12,
        RoleUpdated = 13,
        RoleDeleted = 14,

        ObjectiveDeleted = 20,
        CompanyObjectiveDeleted = 21,
        KeyResultDeleted = 22,

        PeriodCurrentChanged = 30,
        PeriodDeleted = 31,
        ObjectivesCarriedOver = 32,
        PeriodClosed = 33,
        PeriodReopened = 34,

        PasswordChanged = 40,
        PasswordReset = 41,
        PasswordResetByEmail = 42,

        DepartmentManagerChanged = 50
    }
}
