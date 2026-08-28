using OkrManagement.Core.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Abstract
{
    public interface IPeriodDal : IEntityRepository<Period>
    {
        /// <summary>The period new objectives land in, or null before any is marked.</summary>
        Task<Period?> GetCurrentAsync();

        /// <summary>Clears the current flag from every period except the given one.</summary>
        Task ClearCurrentExceptAsync(int periodId);
    }
}
