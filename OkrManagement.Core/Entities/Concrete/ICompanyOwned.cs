namespace OkrManagement.Core.Entities.Concrete
{
    /// <summary>
    /// A row that belongs to exactly one company. Reads are narrowed to the
    /// caller's company by a query filter; a new row with no company set takes
    /// the caller's when it is saved.
    /// </summary>
    public interface ICompanyOwned
    {
        int CompanyId { get; set; }
    }
}
