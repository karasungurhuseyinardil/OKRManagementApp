using AutoMapper;
using Microsoft.Extensions.Logging;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Objective;
using OkrManagement.ViewModel.OkrObjectiveTransaction;

namespace OkrManagement.Business.Concrete
{
    public class OkrObjectiveTransactionManager : IOkrObjectiveTransactionService
    {
        private readonly IOkrObjectiveTransactionDal _okrObjectiveTransactionDal;
        private readonly IOkrObjectiveDal _okrObjectiveDal;
        private readonly IMapper _mapper;
        private readonly ILogger<OkrObjectiveTransactionManager> _logger;

        public OkrObjectiveTransactionManager(IOkrObjectiveTransactionDal okrObjectiveTransactionDal, IOkrObjectiveDal okrObjectiveDal, IMapper mapper,
            ILogger<OkrObjectiveTransactionManager> logger)
        {
            _okrObjectiveTransactionDal = okrObjectiveTransactionDal;
            _okrObjectiveDal = okrObjectiveDal;
            _mapper = mapper;
            _logger = logger;
        }

        // Okr vazgeçilme işlemini eklemek için 
        public async Task<IResult> CreateOkrObjectiveTransaction(AddOkrObjectiveTransactionViewModel okrObjectiveTransactionViewModel)
        {
            var okrObjectiveTransaction = _mapper.Map<OkrObjectiveTransaction>(okrObjectiveTransactionViewModel);
            okrObjectiveTransaction.UpdatedDate = DateTime.UtcNow;
            okrObjectiveTransaction.IsActive = true;

            var okrObjective = await _okrObjectiveDal.GetAsync(okr => okr.Id == okrObjectiveTransactionViewModel.OkrObjectiveId);
            if (okrObjective is null)
            {
                return new ErrorResult(Messages.ObjectiveNotFound, (int)HttpStatusCode.NotFound);
            }

            okrObjective.StatusId = okrObjectiveTransactionViewModel.StatusId;

            try
            {
                await _okrObjectiveDal.UpdateAsync(okrObjective);
                await _okrObjectiveTransactionDal.AddAsync(okrObjectiveTransaction);
                return new SuccessResult(Messages.OkrObjectiveTransactionSuccess);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OkrObjectiveTransactionManager.CreateOkrObjectiveTransaction failed.");
                return new ErrorResult(Messages.OkrObjectiveTransactionFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IDataResult<OkrObjectiveTViewModel>> GetOkrObjectiveTransactionAsync(int okrObjectiveId)
        {
            try
            {
                var okrObjectiveTViewModel = await _okrObjectiveDal.GetOkrObjectiveWithTransactionsAsync(okrObjectiveId);

                if (okrObjectiveTViewModel == null)
                {
                    return new ErrorDataResult<OkrObjectiveTViewModel>(Messages.OkrObjectiveTransactionNotFound, (int)HttpStatusCode.NotFound);
                }

                return new SuccessDataResult<OkrObjectiveTViewModel>(okrObjectiveTViewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OkrObjectiveTransactionManager.GetOkrObjectiveTransactionAsync failed.");
                return new ErrorDataResult<OkrObjectiveTViewModel>(Messages.OkrObjectiveTransactionFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

    }
}
