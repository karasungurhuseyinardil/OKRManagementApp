namespace OkrManagement.DataAccess.Abstract
{
    /// <summary>
    /// Reads the raw rows the dashboards are computed from. It decides nothing:
    /// who may see what, and how the figures are worked out, live in
    /// DashboardManager, so web and mobile get the same answer.
    /// </summary>
    public interface IDashboardDal
    {
        /// <summary>The given period, or the current one when none is given.</summary>
        Task<DashboardPeriod?> GetPeriodAsync(int? periodId);

        /// <summary>Every active user, with their place in the reporting line.</summary>
        Task<List<DashboardPerson>> GetPeopleAsync();

        Task<List<DashboardDepartment>> GetDepartmentsAsync();

        /// <summary>Every active objective in the period, with key results and their history.</summary>
        Task<List<DashboardObjective>> GetObjectivesAsync(int periodId);

        /// <summary>Every active company objective in the period, with the objectives linked to it.</summary>
        Task<List<DashboardCompanyObjective>> GetCompanyObjectivesAsync(int periodId);
    }

    public sealed record DashboardPeriod(int Id, string Name, DateTime StartDate, DateTime EndDate, bool IsClosed);

    public sealed record DashboardPerson(int Id, string Name, int? ManagerId, int? DepartmentId, string? DepartmentName);

    public sealed record DashboardDepartment(int Id, string Name, int? ManagerId);

    /// <summary>One recorded progress update of a key result.</summary>
    public sealed record DashboardTransaction(DateTime Date, int StartingRate, int EndingRate);

    public sealed record DashboardKeyResult(
        int Id,
        string Title,
        int OwnerId,
        string OwnerName,
        int Weight,
        int Progress,
        DateTime TargetDate,
        DateTime UpdatedDate,
        IReadOnlyList<DashboardTransaction> Transactions);

    public sealed record DashboardObjective(
        int Id,
        string Title,
        int Weight,
        int Progress,
        int? StatusId,
        DateTime UpdatedDate,
        IReadOnlyList<int> OwnerIds,
        IReadOnlyList<DashboardKeyResult> KeyResults);

    public sealed record DashboardCompanyObjective(
        int Id,
        string Title,
        int Weight,
        int Progress,
        int? StatusId,
        IReadOnlyList<int> LinkedObjectiveIds);
}
