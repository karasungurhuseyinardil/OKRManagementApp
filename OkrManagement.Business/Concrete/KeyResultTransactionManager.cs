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
using OkrManagement.ViewModel.KeyResultTransaction;

namespace OkrManagement.Business.Concrete
{
    public class KeyResultTransactionManager : IKeyResultTransactionService
    {
        private readonly IKeyResultTransactionDal _keyResultTransactionDal;
        private readonly IKeyResultDal _keyResultDal;
        private readonly IOkrObjectiveDal _objectiveDal;
        private readonly IPeriodService _periodService;
        private readonly IMapper _mapper;
        private readonly ICurrentUserService _currentUser;
        private readonly ILogger<KeyResultTransactionManager> _logger;

        public KeyResultTransactionManager(IKeyResultTransactionDal keyResultTransactionDal, IKeyResultDal keyResultDal,
            IOkrObjectiveDal objectiveDal, IPeriodService periodService, IMapper mapper,
            ICurrentUserService currentUser, ILogger<KeyResultTransactionManager> logger)
        {
            _keyResultTransactionDal = keyResultTransactionDal;
            _keyResultDal = keyResultDal;
            _objectiveDal = objectiveDal;
            _periodService = periodService;
            _mapper = mapper;
            _currentUser = currentUser;
            _logger = logger;
        }

        public async Task<IResult> CreateKeyResultTransaction(AddKeyResultTransactionViewModel addKeyResultTransactionViewModel)
        {
            var keyResult = await _keyResultDal.GetAsync(kr => kr.Id == addKeyResultTransactionViewModel.KeyResultId);
            if (keyResult is null)
            {
                return new ErrorResult(Messages.KeyResultNotFound, (int)HttpStatusCode.NotFound);
            }

            // Writing a check-in is changing the key result's record, so reading
            // other people's (TeamOKRs.View) is not enough.
            if (keyResult.OwnerId != _currentUser.UserId && !_currentUser.CanEditOthersOkrs())
            {
                return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
            }

            if (await _periodService.IsObjectiveInClosedPeriodAsync(_objectiveDal, keyResult.OkrObjectiveId))
            {
                return new ErrorResult(Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest);
            }

            try
            {
                var keyResultTransaction = _mapper.Map<KeyResultTransaction>(addKeyResultTransactionViewModel);

                // The entry records who made the change, so it comes from the token
                // rather than the body.
                keyResultTransaction.UpdatedByUserId = _currentUser.UserId > 0
                    ? _currentUser.UserId
                    : addKeyResultTransactionViewModel.UpdatedByUserId;

                await _keyResultTransactionDal.AddAsync(keyResultTransaction);
                return new SuccessResult(Messages.KeyResultTransactionSuccessAdded);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KeyResultTransactionManager.CreateKeyResultTransaction failed.");
                return new ErrorResult(Messages.KeyResultTransactionFailedAdded, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IDataResult<List<KeyResultTransactionViewModel>>> GetKeyResultTransactionsAsync(int keyResultId)
        {
            var keyResult = await _keyResultDal.GetAsync(kr => kr.Id == keyResultId);
            if (keyResult is null)
            {
                return new ErrorDataResult<List<KeyResultTransactionViewModel>>(Messages.KeyResultNotFound, (int)HttpStatusCode.NotFound);
            }

            if (!IsOwnerOrElevated(keyResult))
            {
                return new ErrorDataResult<List<KeyResultTransactionViewModel>>(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
            }

            try
            {
                var transactions = await _keyResultTransactionDal.GetByKeyResultIdAsync(keyResultId);

                // A key result nobody has checked in on yet has an empty history.
                return new SuccessDataResult<List<KeyResultTransactionViewModel>>(
                    transactions, Messages.KeyResultTransactionsListed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KeyResultTransactionManager.GetKeyResultTransactionsAsync failed.");
                return new ErrorDataResult<List<KeyResultTransactionViewModel>>(
                    Messages.KeyResultTransactionsFailedListed, (int)HttpStatusCode.InternalServerError);
            }
        }

        /// <summary>
        /// History belongs to the key result's owner; anyone allowed to see other
        /// people's objectives may read it too.
        /// </summary>
        private bool IsOwnerOrElevated(KeyResult keyResult) =>
            keyResult.OwnerId == _currentUser.UserId || _currentUser.CanViewOthersOkrs();
    }
}
