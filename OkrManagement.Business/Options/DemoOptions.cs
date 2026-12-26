namespace OkrManagement.Business.Options
{
    /// <summary>
    /// Signing in to the demo companies without a password, from the <c>Demo</c>
    /// configuration section. Off unless asked for: it lets anyone who can reach
    /// the API into the accounts named here, and into nothing else.
    /// </summary>
    public sealed class DemoOptions
    {
        public const string SectionName = "Demo";

        public const string Manager = "manager";
        public const string Member = "member";

        /// <summary>Whether the login page may offer the demo accounts.</summary>
        public bool LoginEnabled { get; set; }

        /// <summary>
        /// The account behind each choice, in a company whose OKRs are written in
        /// the visitor's language. Fixed here rather than sent by the client, so a
        /// request can never name an account of its own. See docs/demo-data.md.
        /// </summary>
        public static string? EmailOf(string? account, string language) => (account, language) switch
        {
            (Manager, "tr") => "selin.kilic@logo-demo.test",
            (Member, "tr") => "yigit.tas@logo-demo.test",
            (Manager, _) => "jessica.phillips@henkel-demo.test",
            (Member, _) => "jordan.parker@henkel-demo.test",
            _ => null
        };
    }
}
