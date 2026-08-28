namespace OkrManagement.ViewModel.User
{
    /// <summary>
    /// Headline counts for the dashboard. Computed in the database so the client
    /// does not have to download every user to count them.
    /// </summary>
    public class UserStatsViewModel
    {
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int AdminCount { get; set; }
        public int ManagerCount { get; set; }
    }
}
