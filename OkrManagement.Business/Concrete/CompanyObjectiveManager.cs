using AutoMapper;
using Microsoft.Extensions.Logging;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.CompanyObjective;

namespace OkrManagement.Business.Concrete
{
    public class CompanyObjectiveManager : ICompanyObjectiveService
    {
        private readonly ICompanyObjectiveDal _companyObjectiveDal;
        private readonly IMapper _mapper;
        private readonly IPeriodService _periodService;
        private readonly ILogger<CompanyObjectiveManager> _logger;

        public CompanyObjectiveManager(ICompanyObjectiveDal companyObjectiveDal, IMapper mapper,
            IPeriodService periodService, ILogger<CompanyObjectiveManager> logger)
        {
            _companyObjectiveDal = companyObjectiveDal;
            _mapper = mapper;
            _periodService = periodService;
            _logger = logger;
        }

        public async Task<IResult> CreateCompanyObjectiveAsync(AddCompanyObjectiveViewModel companyObjectiveViewModel)
        {
            var companyObjective = _mapper.Map<CompanyObjective>(companyObjectiveViewModel);
            companyObjective.Progress = 0;
            companyObjective.CreatedDate = DateTime.UtcNow;
            companyObjective.UpdatedDate = DateTime.UtcNow;
            companyObjective.IsActive = true;
            companyObjective.PeriodId = companyObjectiveViewModel.PeriodId ?? await _periodService.GetCurrentPeriodIdAsync();
            try
            {
                await _companyObjectiveDal.AddAsync(companyObjective);
                return new SuccessResult(Messages.CompanyObjectiveSuccessAdded);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CompanyObjectiveManager.CreateCompanyObjectiveAsync failed.");
                return new ErrorResult(Messages.CompanyObjectiveFailedAdded, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> DeleteCompanyObjectiveAsync(int id)
        {
            try
            {
                var existingObjective = await _companyObjectiveDal.GetAsync(co => co.Id == id);

                if (existingObjective == null)
                {
                    return new ErrorResult(Messages.CompanyObjectiveNotFound, (int)HttpStatusCode.NotFound);
                }

                await _companyObjectiveDal.DeleteAsync(existingObjective);
                return new SuccessResult(Messages.CompanyObjectiveSuccessDeleted);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CompanyObjectiveManager.DeleteCompanyObjectiveAsync failed.");
                return new ErrorResult(Messages.CompanyObjectiveFailedDeleted, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IDataResult<List<CompanyObjectiveViewModel>>> GetAllCompanyObjectivesAsync(int? periodId = null)
        {
            try
            {
                var companyObjectives = await _companyObjectiveDal
                    .GetAllAsync(co => co.IsActive && (periodId == null || co.PeriodId == periodId));
                var companyObjectiveViewModels = _mapper.Map<List<CompanyObjectiveViewModel>>(companyObjectives);

                var totalWeight = companyObjectives.Sum(co => co.Weight);

                foreach (var objective in companyObjectiveViewModels)
                {
                    objective.TotalWeight = totalWeight;
                }

                return new SuccessDataResult<List<CompanyObjectiveViewModel>>(companyObjectiveViewModels, Messages.CompanyObjectivesListed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CompanyObjectiveManager.GetAllCompanyObjectivesAsync failed.");
                return new ErrorDataResult<List<CompanyObjectiveViewModel>>(Messages.CompanyObjectivesFailedListed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IDataResult<CompanyObjectiveDetailViewModel>> GetCompanyObjectiveWithOkrObjectivesAsync(int companyObjectiveId)
        {
            var companyObjectives = await _companyObjectiveDal.GetCompanyObjectiveWithOkrObjectivesAsync(companyObjectiveId);
            if (companyObjectives == null)
            {
                return new ErrorDataResult<CompanyObjectiveDetailViewModel>(Messages.CompanyObjectiveNotFound, (int)HttpStatusCode.NotFound);
            }
            var companyObjectivesViewModel = _mapper.Map<CompanyObjectiveDetailViewModel>(companyObjectives);
            return new SuccessDataResult<CompanyObjectiveDetailViewModel>(companyObjectivesViewModel, Messages.CompanyObjectivesListed);
        }

        public async Task<IResult> UpdateCompanyObjectiveAsync(UpdateCompanyObjectiveViewModel companyObjectiveViewModel, int id)
        {
            try
            {
                var existingObjective = await _companyObjectiveDal.GetAsync(co => co.Id == id);
                if (existingObjective == null)
                {
                    return new ErrorResult(Messages.CompanyObjectiveNotFound, (int)HttpStatusCode.NotFound);
                }

                // Sadece gönderilen alanları güncelle
                if (!string.IsNullOrEmpty(companyObjectiveViewModel.Title))
                {
                    existingObjective.Title = companyObjectiveViewModel.Title;
                }
                if (companyObjectiveViewModel.Weight.HasValue)
                {
                    existingObjective.Weight = companyObjectiveViewModel.Weight.Value;
                }
                if (companyObjectiveViewModel.Progress.HasValue)
                {
                    existingObjective.Progress = companyObjectiveViewModel.Progress.Value;
                }
                existingObjective.UpdatedDate = DateTime.UtcNow;

                await _companyObjectiveDal.UpdateAsync(existingObjective);
                return new SuccessResult(Messages.CompanyObjectiveSuccessUpdated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CompanyObjectiveManager.UpdateCompanyObjectiveAsync failed.");
                return new ErrorResult(Messages.CompanyObjectiveFailedUpdated, (int)HttpStatusCode.InternalServerError);
            }
        }
    }
}