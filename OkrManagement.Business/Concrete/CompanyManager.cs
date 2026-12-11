using System.Net;
using Microsoft.Extensions.Logging;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Core.Utilities;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Company;

namespace OkrManagement.Business.Concrete
{
    public class CompanyManager : ICompanyService
    {
        private const int MaxNameLength = 150;

        private readonly ICompanyDal _companyDal;
        private readonly ILogger<CompanyManager> _logger;

        public CompanyManager(ICompanyDal companyDal, ILogger<CompanyManager> logger)
        {
            _companyDal = companyDal;
            _logger = logger;
        }

        public async Task<IDataResult<List<CompanyViewModel>>> GetAllAsync() =>
            new SuccessDataResult<List<CompanyViewModel>>(await _companyDal.GetListAsync(), Messages.CompaniesListed);

        public async Task<IDataResult<CompanyViewModel>> CreateAsync(SaveCompanyViewModel model)
        {
            var name = model.Name?.Trim() ?? string.Empty;
            var error = await CheckNameAsync(name, exceptId: null);
            if (error is not null)
            {
                return new ErrorDataResult<CompanyViewModel>(error, (int)HttpStatusCode.BadRequest);
            }

            try
            {
                var company = new Company
                {
                    Name = name,
                    NormalizedName = SearchNormalizer.Normalize(name),
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow,
                    UpdatedDate = DateTime.UtcNow
                };

                await _companyDal.AddAsync(company);

                return new SuccessDataResult<CompanyViewModel>(
                    new CompanyViewModel { Id = company.Id, Name = company.Name, IsActive = true },
                    Messages.CompanyAdded);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CompanyManager.CreateAsync failed.");
                return new ErrorDataResult<CompanyViewModel>(Messages.CompanySaveFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> UpdateAsync(int id, SaveCompanyViewModel model)
        {
            var company = await _companyDal.GetAsync(c => c.Id == id);
            if (company is null)
            {
                return new ErrorResult(Messages.CompanyNotFound, (int)HttpStatusCode.NotFound);
            }

            // Only what is given changes: switching a company on or off sends no name.
            var name = model.Name is null ? company.Name : model.Name.Trim();
            if (model.Name is not null)
            {
                var error = await CheckNameAsync(name, exceptId: id);
                if (error is not null)
                {
                    return new ErrorResult(error, (int)HttpStatusCode.BadRequest);
                }
            }

            // The company everything predating companies lives in holds the
            // administrator's own account; switching it off would lock them out.
            if (model.IsActive == false && id == Company.DefaultCompanyId)
            {
                return new ErrorResult(Messages.DefaultCompanyCannotBeDeactivated, (int)HttpStatusCode.BadRequest);
            }

            try
            {
                company.Name = name;
                company.NormalizedName = SearchNormalizer.Normalize(name);
                company.IsActive = model.IsActive ?? company.IsActive;
                company.UpdatedDate = DateTime.UtcNow;
                await _companyDal.UpdateAsync(company);

                return new SuccessResult(Messages.CompanyUpdated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CompanyManager.UpdateAsync failed.");
                return new ErrorResult(Messages.CompanySaveFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        private async Task<string?> CheckNameAsync(string name, int? exceptId)
        {
            if (name.Length is 0 or > MaxNameLength)
            {
                return Messages.CompanyNameInvalid;
            }

            var normalized = SearchNormalizer.Normalize(name);
            var taken = await _companyDal.GetAsync(c => c.NormalizedName == normalized && c.Id != (exceptId ?? 0));

            return taken is null ? null : Messages.CompanyNameTaken;
        }
    }
}
