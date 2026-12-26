using AutoMapper;
using Microsoft.Extensions.Logging;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Business.Extensions;
using OkrManagement.Core.Abstractions;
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
        private readonly IOkrObjectiveUserDal _okrObjectiveUserDal;
        private readonly IPeriodService _periodService;
        private readonly ICurrentUserService _currentUser;
        private readonly IProgressRollupService _progressRollup;
        private readonly IMapper _mapper;
        private readonly ILogger<OkrObjectiveTransactionManager> _logger;
        private readonly ITeamAccessService _teamAccess;

        public OkrObjectiveTransactionManager(IOkrObjectiveTransactionDal okrObjectiveTransactionDal, IOkrObjectiveDal okrObjectiveDal,
            IOkrObjectiveUserDal okrObjectiveUserDal, IPeriodService periodService, ICurrentUserService currentUser,
            IProgressRollupService progressRollup, IMapper mapper, ILogger<OkrObjectiveTransactionManager> logger,
            ITeamAccessService teamAccess)
        {
            _teamAccess = teamAccess;
            _progressRollup = progressRollup;
            _okrObjectiveTransactionDal = okrObjectiveTransactionDal;
            _okrObjectiveDal = okrObjectiveDal;
            _okrObjectiveUserDal = okrObjectiveUserDal;
            _periodService = periodService;
            _currentUser = currentUser;
            _mapper = mapper;
            _logger = logger;
        }

        // Okr vazgeçilme işlemini eklemek için
        public async Task<IResult> CreateOkrObjectiveTransaction(AddOkrObjectiveTransactionViewModel okrObjectiveTransactionViewModel)
        {
            var okrObjective = await _okrObjectiveDal.GetAsync(okr =>
                okr.Id == okrObjectiveTransactionViewModel.OkrObjectiveId && okr.IsActive);
            if (okrObjective is null)
            {
                return new ErrorResult(Messages.ObjectiveNotFound, (int)HttpStatusCode.NotFound);
            }

            // Changing an objective's status - cancelling it, marking it done - is
            // editing it, and asks for what editing asks for.
            if (!await _teamAccess.CanEditOkrsOfAsync(await OwnerIdsAsync(okrObjective.Id)))
            {
                return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
            }

            if (await _periodService.IsPeriodClosedAsync(okrObjective.PeriodId))
            {
                return new ErrorResult(Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest);
            }

            var okrObjectiveTransaction = _mapper.Map<OkrObjectiveTransaction>(okrObjectiveTransactionViewModel);

            // The entry records who made the change, so it comes from the token
            // rather than the body.
            okrObjectiveTransaction.UpdatedByUserId = _currentUser.UserId;
            okrObjectiveTransaction.UpdatedDate = DateTime.UtcNow;
            okrObjectiveTransaction.IsActive = true;

            okrObjective.StatusId = okrObjectiveTransactionViewModel.StatusId;
            okrObjective.UpdatedDate = DateTime.UtcNow;

            try
            {
                await _okrObjectiveDal.UpdateAsync(okrObjective);
                await _okrObjectiveTransactionDal.AddAsync(okrObjectiveTransaction);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OkrObjectiveTransactionManager.CreateOkrObjectiveTransaction failed.");
                return new ErrorResult(Messages.OkrObjectiveTransactionFailed, (int)HttpStatusCode.InternalServerError);
            }

            // Cancelling takes the objective out of what it fed - its company
            // objective, a key result it was taken on from - and reinstating it
            // puts it back.
            try
            {
                await _progressRollup.RecalculateForObjectiveAsync(okrObjective.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Rolling up objective {ObjectiveId} after a status change failed.", okrObjective.Id);
            }

            return new SuccessResult(Messages.OkrObjectiveTransactionSuccess);
        }

        public async Task<IDataResult<OkrObjectiveTViewModel>> GetOkrObjectiveTransactionAsync(int okrObjectiveId)
        {
            // An objective's history names the people who changed it; it is read
            // by its owner, or by whoever leads them with TeamOKRs.View.
            if (!await _teamAccess.CanViewOkrsOfAsync(await OwnerIdsAsync(okrObjectiveId)))
            {
                return new ErrorDataResult<OkrObjectiveTViewModel>(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
            }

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

        private async Task<List<int>> OwnerIdsAsync(int okrObjectiveId) =>
            (await _okrObjectiveUserDal.GetAllAsync(ou => ou.OkrObjectiveId == okrObjectiveId && ou.IsActive))
                .Select(ou => ou.UserId)
                .OfType<int>()
                .ToList();
    }
}
