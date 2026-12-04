namespace OkrManagement.Business.Options
{
    /// <summary>
    /// Thresholds behind the dashboard health score, from the <c>Dashboard</c>
    /// configuration section. The defaults are what the product ships with; a
    /// company that reviews more strictly can tighten them without a release.
    /// </summary>
    public sealed class DashboardOptions
    {
        public const string SectionName = "Dashboard";

        /// <summary>
        /// Up to this many points behind the calendar is on track. Work does not
        /// move in a straight line, so a little slack is normal.
        /// </summary>
        public int AtRiskGap { get; set; } = 10;

        /// <summary>More than this many points behind is off track; in between is at risk.</summary>
        public int OffTrackGap { get; set; } = 25;

        /// <summary>An open key result due within this many days is listed as due soon.</summary>
        public int DueSoonDays { get; set; } = 7;

        /// <summary>How many items each attention list returns at most.</summary>
        public int AttentionListSize { get; set; } = 20;
    }
}
