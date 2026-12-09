using AutoMapper;
using Microsoft.Extensions.Logging;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Core.Abstractions;
using OkrManagement.Core.Utilities;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Department;

namespace OkrManagement.Business.Concrete
{
    public class DepartmentManager : IDepartmentService
    {
        private readonly IDepartmentDal _departmentDal;
        private readonly IUserDal _userDal;
        private readonly IMapper _mapper;
        private readonly ILogger<DepartmentManager> _logger;
        private readonly ICompanyScope _companyScope;

        public DepartmentManager(IDepartmentDal departmentDal, IUserDal userDal, IMapper mapper,
            ILogger<DepartmentManager> logger, ICompanyScope companyScope)
        {
            _companyScope = companyScope;
            _departmentDal = departmentDal;
            _userDal = userDal;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<IDataResult<List<DepartmentViewModel>>> GetAllDepartmentsAsync()
        {
            try
            {
                var departments = await _departmentDal.GetAllAsync(d => d.IsActive);
                var departmentViewModels = _mapper.Map<List<DepartmentViewModel>>(departments);
                return new SuccessDataResult<List<DepartmentViewModel>>(departmentViewModels, "Departmanlar listelendi.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DepartmentManager.GetAllDepartmentsAsync failed.");
                return new ErrorDataResult<List<DepartmentViewModel>>(
                    "Departmanlar listelenirken bir hata oluştu.",
                    (int)HttpStatusCode.InternalServerError
                );
            }
        }

        public async Task<IResult> CreateDepartmentAsync(DepartmentViewModel departmentViewModel)
        {
            try
            {
                // Names are unique within a company, not across them.
                var companyId = _companyScope.CurrentCompanyId ?? Company.DefaultCompanyId;
                var existing = await _departmentDal.GetAsync(d => d.CompanyId == companyId && d.Name.ToLower() == departmentViewModel.Name.ToLower() && d.IsActive);
                if (existing != null)
                {
                    return new ErrorResult("Bu isimde bir departman zaten mevcut.", (int)HttpStatusCode.BadRequest);
                }

                var department = _mapper.Map<Department>(departmentViewModel);
                department.CreatedDate = DateTime.UtcNow;
                department.UpdatedDate = DateTime.UtcNow;
                department.IsActive = true;
                department.CompanyId = companyId;
                department.NormalizedName = SearchNormalizer.Normalize(department.Name);
                await _departmentDal.AddAsync(department);

                return new SuccessResult(Messages.DepartmentAdded);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DepartmentManager.CreateDepartmentAsync failed.");
                return new ErrorResult(Messages.DepartmentAddFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> UpdateDepartmentAsync(int id, DepartmentViewModel departmentViewModel)
        {
            try
            {
                var department = await _departmentDal.GetAsync(d => d.Id == id);
                if (department == null)
                {
                    return new ErrorResult(Messages.DepartmentNotFound, (int)HttpStatusCode.NotFound);
                }

                // Check duplicate name (case-insensitive, excluding current)
                if (!string.IsNullOrWhiteSpace(departmentViewModel.Name) &&
                    !department.Name.Equals(departmentViewModel.Name, StringComparison.OrdinalIgnoreCase))
                {
                    var duplicate = await _departmentDal.GetAsync(d => d.CompanyId == department.CompanyId && d.Name.ToLower() == departmentViewModel.Name.ToLower() && d.Id != id && d.IsActive);
                    if (duplicate != null)
                    {
                        return new ErrorResult("Bu isimde bir departman zaten mevcut.", (int)HttpStatusCode.BadRequest);
                    }
                }

                department.Name = departmentViewModel.Name;
                department.NormalizedName = SearchNormalizer.Normalize(department.Name);
                department.UpdatedDate = DateTime.UtcNow;
                await _departmentDal.UpdateAsync(department);

                return new SuccessResult(Messages.DepartmentUpdated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DepartmentManager.UpdateDepartmentAsync failed.");
                return new ErrorResult(Messages.DepartmentUpdateFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> DeleteDepartmentAsync(int id)
        {
            try
            {
                var department = await _departmentDal.GetAsync(d => d.Id == id);
                if (department == null)
                {
                    return new ErrorResult(Messages.DepartmentNotFound, (int)HttpStatusCode.NotFound);
                }

                // Check if any active users belong to this department
                var usersInDept = await _userDal.GetAllAsync(u => u.DepartmentID == id && u.IsActive);
                if (usersInDept.Any())
                {
                    return new ErrorResult(
                        Messages.DepartmentHasActiveUsers,
                        (int)HttpStatusCode.BadRequest,
                        [usersInDept.Count]
                    );
                }

                await _departmentDal.HardDeleteAsync(department);
                return new SuccessResult(Messages.DepartmentDeleted);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DepartmentManager.DeleteDepartmentAsync failed.");
                return new ErrorResult(Messages.DepartmentDeleteFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<int?> GetDepartmentIdByNameAsync(string departmentName)
        {
            var department = await _departmentDal.GetAsync(d => d.Name == departmentName);
            return department?.Id;
        }

        public async Task<bool> IsUserDepartmentManagerAsync(int id)
        {
            var departmentmanager = await _departmentDal.GetAsync(d => d.DepartmentManagerID == id);
            return departmentmanager != null;
        }
    }
}