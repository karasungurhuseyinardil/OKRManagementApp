namespace OkrManagement.Core.Abstractions
{
    /// <summary>
    /// Which company the current request works in. Every signed-in user but an
    /// administrator is held to their own company; an administrator sees every
    /// company unless they pick one.
    /// </summary>
    public interface ICompanyScope
    {
        /// <summary>
        /// The company reads are narrowed to, or null for no narrowing: an
        /// administrator who picked no company, or a request with no signed-in
        /// user (sign-in, password reset, startup work).
        /// </summary>
        int? FilterCompanyId { get; }

        /// <summary>
        /// The company new rows land in: the one being filtered to, else the
        /// caller's own. Null with no signed-in user.
        /// </summary>
        int? CurrentCompanyId { get; }

        /// <summary>True for the administrator, who may work across companies.</summary>
        bool IsCrossCompany { get; }
    }

    /// <summary>No narrowing at all: design-time tooling, seeding, tests of the data layer.</summary>
    public sealed class UnscopedCompanyScope : ICompanyScope
    {
        public static readonly UnscopedCompanyScope Instance = new();

        public int? FilterCompanyId => null;

        public int? CurrentCompanyId => null;

        public bool IsCrossCompany => true;
    }
}
