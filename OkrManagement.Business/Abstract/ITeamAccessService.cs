namespace OkrManagement.Business.Abstract
{
    /// <summary>
    /// Whose OKRs the caller may read, change or delete. Everyone has their own,
    /// an Admin has everyone's. Anyone else needs the matching TeamOKRs
    /// permission, and it reaches only their team: the people below them in the
    /// reporting line, and the members of a department they manage.
    /// </summary>
    public interface ITeamAccessService
    {
        /// <summary>May read the OKRs of at least one of these owners.</summary>
        Task<bool> CanViewOkrsOfAsync(params IReadOnlyCollection<int> ownerIds);

        /// <summary>May change the OKRs of at least one of these owners.</summary>
        Task<bool> CanEditOkrsOfAsync(params IReadOnlyCollection<int> ownerIds);

        /// <summary>
        /// May delete the OKRs of at least one of these owners. Kept apart from
        /// editing on purpose: the seeded Manager role has <c>TeamOKRs.Edit</c>
        /// but not <c>TeamOKRs.Delete</c>.
        /// </summary>
        Task<bool> CanDeleteOkrsOfAsync(params IReadOnlyCollection<int> ownerIds);
    }
}
