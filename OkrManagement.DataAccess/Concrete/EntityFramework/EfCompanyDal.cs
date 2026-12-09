using Microsoft.EntityFrameworkCore;
using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Company;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfCompanyDal : EfEntityRepositoryBase<Company, OkrManagementContext>, ICompanyDal
    {
        private readonly OkrManagementContext _context;

        public EfCompanyDal(OkrManagementContext context) : base(context)
        {
            _context = context;
        }

        public Task<List<CompanyViewModel>> GetListAsync() =>
            _context.Companies
                .OrderBy(c => c.Name)
                .Select(c => new CompanyViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    IsActive = c.IsActive,
                    UserCount = _context.Users.Count(u => u.CompanyId == c.Id && u.IsActive),
                    DepartmentCount = _context.Departments.Count(d => d.CompanyId == c.Id && d.IsActive)
                })
                .ToListAsync();
    }
}
