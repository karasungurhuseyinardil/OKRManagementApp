namespace OkrManagement.ViewModel.Dashboard
{
    /// <summary>
    /// Whose objectives a dashboard reads. Web and mobile send the same values,
    /// and the server decides whether the caller may see them.
    /// </summary>
    public static class DashboardScope
    {
        /// <summary>One person: the caller, or someone below them when userId is given.</summary>
        public const string Me = "me";

        /// <summary>Everyone below a person in the reporting line, that person included.</summary>
        public const string Team = "team";

        /// <summary>Everyone in one department.</summary>
        public const string Department = "department";

        /// <summary>Every objective in the period.</summary>
        public const string Company = "company";

        public static readonly string[] All = [Me, Team, Department, Company];
    }

    /// <summary>
    /// How an objective or key result stands against the time that has passed.
    /// Sent as these strings so both clients can map them to their own colours.
    /// </summary>
    public static class DashboardHealth
    {
        public const string OnTrack = "onTrack";
        public const string AtRisk = "atRisk";
        public const string OffTrack = "offTrack";
        public const string Completed = "completed";
        public const string Cancelled = "cancelled";
    }

    /// <summary>The query every dashboard endpoint takes.</summary>
    public class DashboardQuery
    {
        public int? PeriodId { get; set; }
        public string Scope { get; set; } = DashboardScope.Me;
        public int? UserId { get; set; }
        public int? DepartmentId { get; set; }
    }

    /// <summary>Objectives by health. Cancelled ones are counted here and nowhere else.</summary>
    public class HealthCountsViewModel
    {
        public int OnTrack { get; set; }
        public int AtRisk { get; set; }
        public int OffTrack { get; set; }
        public int Completed { get; set; }
        public int Cancelled { get; set; }
    }

    /// <summary>The headline figures for one scope in one period.</summary>
    public class DashboardSummaryViewModel
    {
        public string Scope { get; set; } = DashboardScope.Me;
        public int PeriodId { get; set; }
        public string PeriodName { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        /// <summary>Share of the period that has passed, 0-100.</summary>
        public int ElapsedPercent { get; set; }

        public int ObjectiveCount { get; set; }
        public int KeyResultCount { get; set; }

        /// <summary>Average of the objectives that still count (cancelled ones left out).</summary>
        public int AverageProgress { get; set; }

        /// <summary>Where the average would be if work kept pace with the calendar.</summary>
        public int ExpectedProgress { get; set; }

        public HealthCountsViewModel Health { get; set; } = new();

        /// <summary>Open key results due within the configured window, overdue ones included.</summary>
        public int DueSoonCount { get; set; }
    }

    /// <summary>One point of the burn-up: where the scope stood, and where it should have.</summary>
    public class TrendPointViewModel
    {
        public DateTime Date { get; set; }
        public int Expected { get; set; }

        /// <summary>Null for dates still ahead, so the line stops at today.</summary>
        public int? Actual { get; set; }
    }

    public class DashboardTrendViewModel
    {
        public string Scope { get; set; } = DashboardScope.Me;
        public int PeriodId { get; set; }
        public List<TrendPointViewModel> Points { get; set; } = [];
    }

    /// <summary>One row of a breakdown: a department, or a person.</summary>
    public class BreakdownRowViewModel
    {
        public int? Id { get; set; }
        public string Name { get; set; } = string.Empty;

        /// <summary>For a person, the department they sit in; lets a client drill down from a department row.</summary>
        public int? DepartmentId { get; set; }

        /// <summary>For a person, the department they sit in.</summary>
        public string? DepartmentName { get; set; }

        /// <summary>For a department, its headcount.</summary>
        public int? UserCount { get; set; }

        public int ObjectiveCount { get; set; }
        public int AverageProgress { get; set; }
        public HealthCountsViewModel Health { get; set; } = new();

        /// <summary>For a person, their objectives: the cells of the heatmap.</summary>
        public List<ObjectiveCellViewModel> Objectives { get; set; } = [];
    }

    public class ObjectiveCellViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public int Progress { get; set; }
        public string Health { get; set; } = DashboardHealth.OnTrack;
    }

    public class DashboardBreakdownViewModel
    {
        public string Scope { get; set; } = DashboardScope.Company;
        public string By { get; set; } = "department";
        public int PeriodId { get; set; }
        public List<BreakdownRowViewModel> Rows { get; set; } = [];
    }

    /// <summary>A key result that needs attention: behind, or due.</summary>
    public class AttentionItemViewModel
    {
        public int KeyResultId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int ObjectiveId { get; set; }
        public string ObjectiveTitle { get; set; } = string.Empty;
        public int OwnerId { get; set; }
        public string OwnerName { get; set; } = string.Empty;
        public int Progress { get; set; }
        public int Expected { get; set; }

        /// <summary>Expected minus actual; positive means behind.</summary>
        public int Gap { get; set; }

        public string Health { get; set; } = DashboardHealth.OnTrack;
        public DateTime TargetDate { get; set; }

        /// <summary>Negative when the target date has passed.</summary>
        public int DaysLeft { get; set; }
    }

    public class DashboardAttentionViewModel
    {
        public string Scope { get; set; } = DashboardScope.Me;
        public int PeriodId { get; set; }

        /// <summary>At risk or off track, furthest behind first.</summary>
        public List<AttentionItemViewModel> Behind { get; set; } = [];

        /// <summary>Open and due within the window (or overdue), soonest first.</summary>
        public List<AttentionItemViewModel> DueSoon { get; set; } = [];
    }

    /// <summary>Company objective, the objectives that feed it, and their key results.</summary>
    public class AlignmentNodeViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public int Weight { get; set; }
        public int Progress { get; set; }
        public string Health { get; set; } = DashboardHealth.OnTrack;

        /// <summary>
        /// Share of the parent's figure this node carries, 0-100. Zero for a
        /// cancelled one, which no longer counts.
        /// </summary>
        public int ContributionPercent { get; set; }

        /// <summary>Owner names for an objective; the owner for a key result.</summary>
        public List<string> Owners { get; set; } = [];

        public List<AlignmentNodeViewModel> Children { get; set; } = [];

        /// <summary>
        /// Linked objectives the caller may not open. Counted, so the tree still
        /// explains the figure, but not described.
        /// </summary>
        public int HiddenChildCount { get; set; }
    }

    public class DashboardAlignmentViewModel
    {
        public int PeriodId { get; set; }
        public List<AlignmentNodeViewModel> CompanyObjectives { get; set; } = [];
    }
}
