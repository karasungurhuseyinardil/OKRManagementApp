using Microsoft.Extensions.Logging;
using System.Net;
using System.Transactions;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Business.Extensions;
using OkrManagement.Common.Enum;
using OkrManagement.Core.Abstractions;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Suggestion;

namespace OkrManagement.Business.Concrete
{
    public class SuggestionManager : ISuggestionService
    {
        private readonly ISuggestionDal _suggestionDal;
        private readonly IKeyResultDal _keyResultDal;
        private readonly IOkrObjectiveDal _objectiveDal;
        private readonly IOkrObjectiveUserDal _objectiveUserDal;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IKeyResultOkrObjectiveDal _keyResultOkrObjectiveDal;
        private readonly ICurrentUserService _currentUser;
        private readonly IPeriodService _periodService;
        private readonly INotificationService _notificationService;
        private readonly IUserDal _userDal;
        private readonly IProgressRollupService _progressRollup;
        private readonly ILogger<SuggestionManager> _logger;

        // What My OKRs offers for a new objective. Zero would leave the accepted
        // work out of its owner's average entirely.
        private const int AcceptedObjectiveWeight = 10;

        public SuggestionManager(ISuggestionDal suggestionDal, IKeyResultDal keyResultDal, IOkrObjectiveDal objectiveDal, IOkrObjectiveUserDal objectiveUserDal, IUnitOfWork unitOfWork, IKeyResultOkrObjectiveDal keyResultOkrObjectiveDal, ICurrentUserService currentUser,
            IPeriodService periodService, INotificationService notificationService, IUserDal userDal,
            IProgressRollupService progressRollup, ILogger<SuggestionManager> logger)
        {
            _userDal = userDal;
            _progressRollup = progressRollup;
            _suggestionDal = suggestionDal;
            _keyResultDal = keyResultDal;
            _objectiveDal = objectiveDal;
            _objectiveUserDal = objectiveUserDal;
            _unitOfWork = unitOfWork;
            _keyResultOkrObjectiveDal = keyResultOkrObjectiveDal;
            _currentUser = currentUser;
            _periodService = periodService;
            _notificationService = notificationService;
            _logger = logger;
        }

        /// <summary>
        /// A key result belongs to the period of the objective that holds it.
        /// </summary>
        private async Task<bool> KeyResultIsInClosedPeriodAsync(KeyResult keyResult)
        {
            var objective = await _objectiveDal.GetAsync(o => o.Id == keyResult.OkrObjectiveId);

            return await _periodService.IsPeriodClosedAsync(objective?.PeriodId);
        }

        //Takım Okrlarını kullanıcılara atama işlemi için
        public async Task<IResult> CreateSuggestionAsync(AddSuggestionViewModel suggestionViewModel)
        {
            // The sender is whoever holds the token; never trust the body with it.
            var currentUserId = _currentUser.UserId;
            if (currentUserId > 0)
            {
                suggestionViewModel.SenderId = currentUserId;
            }

            var keyResult = await _keyResultDal.GetAsync(kr => kr.Id == suggestionViewModel.KeyResultId && kr.IsActive);
            if (keyResult is null)
            {
                return new ErrorResult(Messages.KeyResultNotFound, (int)HttpStatusCode.NotFound);
            }

            // A suggestion offers your own work to someone. Someone else's key
            // result is not yours to hand out.
            if (keyResult.OwnerId != suggestionViewModel.SenderId)
            {
                return new ErrorResult(Messages.SuggestionNotYourKeyResult, (int)HttpStatusCode.Forbidden);
            }

            // A closed quarter is finished being worked on. Accepting would write
            // an assignment against it, and the rollup would rightly refuse to
            // move the key result - so the receiver would take on work that could
            // never count anywhere.
            if (await KeyResultIsInClosedPeriodAsync(keyResult))
            {
                return new ErrorResult(Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest);
            }

            var receiverIds = suggestionViewModel.ReceiverIds
                .Where(id => id != suggestionViewModel.SenderId)
                .Distinct()
                .ToList();

            if (receiverIds.Count == 0)
            {
                return new ErrorResult(Messages.SuggestionNoReceivers, (int)HttpStatusCode.BadRequest);
            }

            // Every receiver gets a notification; an id that is nobody would fail
            // on the foreign key, and a deactivated account would never read it.
            var receivers = await _userDal.GetAllAsync(u => receiverIds.Contains(u.Id) && u.IsActive);
            if (receivers.Count != receiverIds.Count)
            {
                return new ErrorResult(Messages.UserNotFound, (int)HttpStatusCode.NotFound);
            }

            suggestionViewModel.ReceiverIds = receiverIds;

            try
            {
                await _suggestionDal.AddSuggestionsAsync(suggestionViewModel);

                await _notificationService.NotifyManyAsync(
                    suggestionViewModel.ReceiverIds,
                    NotificationType.SuggestionReceived,
                    AuditMessages.NotificationSuggestionReceived,
                    [keyResult.Title],
                    link: "/pending-okrs",
                    referenceId: suggestionViewModel.KeyResultId);

                return new SuccessResult(Messages.SuggestionSuccess);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SuggestionManager.CreateSuggestionAsync failed.");
                return new ErrorResult(Messages.SuggestionError, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> ApproveSuggestionAsync(int suggestionId)
        {
            try
            {
                await _unitOfWork.BeginTransactionAsync();

                var suggestion = await _suggestionDal.GetAsync(s => s.Id == suggestionId);
                if (suggestion == null)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return new ErrorResult(Messages.SuggestionNotFound, (int)HttpStatusCode.NotFound);
                }

                if (suggestion.ReceiverId is not int receiverId)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return new ErrorResult(Messages.SuggestionReceiversMissing, (int)HttpStatusCode.BadRequest);
                }

                // Only the receiver decides on their own suggestion.
                if (!IsReceiver(receiverId) && !_currentUser.CanEditOthersOkrs())
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
                }

                // Accepting creates an objective; a second accept would create a
                // second one.
                if (suggestion.isAccepted)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return new ErrorResult(Messages.SuggestionAlreadyAccepted, (int)HttpStatusCode.Conflict);
                }

                suggestion.isAccepted = true;
                await _suggestionDal.UpdateAsync(suggestion);

                var keyResult = await _keyResultDal.GetAsync(kr => kr.Id == suggestion.KeyResultId);
                if (keyResult == null)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return new ErrorResult(Messages.KeyResultNotFound, (int)HttpStatusCode.NotFound);
                }

                // The period may have closed while the suggestion sat in the
                // inbox. The offer is stale then, and taking it on would be work
                // that counts for nobody.
                if (await KeyResultIsInClosedPeriodAsync(keyResult))
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return new ErrorResult(Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest);
                }

                //Atanan key resultları Okr oluşturmak için
                var objective = new OkrObjective
                {
                    Title = keyResult.Title,
                    CreatedDate = DateTime.UtcNow,
                    UpdatedDate = DateTime.UtcNow,
                    Weight = AcceptedObjectiveWeight,
                    // Picks up where the key result stands. Starting at zero would
                    // drag the sender's figure down the moment it was accepted.
                    Progress = keyResult.Progress ?? 0,
                    IsActive = true,
                    PeriodId = await _periodService.GetCurrentPeriodIdAsync()
                };
                await _objectiveDal.AddAsync(objective);

                var objectiveUser = new OkrObjectiveUser
                {
                    OkrObjectiveId = objective.Id,
                    UserId = receiverId
                };
                objectiveUser.IsActive = true;

                await _objectiveUserDal.AddAsync(objectiveUser);

                //Okr'ın hangi key resulttan oluşturulduğunu tutmak için
                var keyResultOkrObjective = new KeyResultOkrObjective
                {
                    KeyResultId = suggestion.KeyResultId,
                    ObjectiveId = objective.Id,
                };
                keyResultOkrObjective.IsActive = true;
                await _keyResultOkrObjectiveDal.AddAsync(keyResultOkrObjective);

                await _unitOfWork.CommitTransactionAsync();

                // From here the key result follows the people who took it on.
                try
                {
                    await _progressRollup.RecalculateForKeyResultAsync(keyResult.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Rolling up key result {KeyResultId} after an accepted suggestion failed.", keyResult.Id);
                }

                if (suggestion.SenderId is int senderId)
                {
                    await _notificationService.NotifyAsync(
                        senderId,
                        NotificationType.SuggestionApproved,
                        AuditMessages.NotificationSuggestionApproved,
                        [keyResult.Title],
                        link: "/team-okrs",
                        referenceId: suggestion.KeyResultId);
                }

                return new SuccessResult(Messages.SuggestionSuccess);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SuggestionManager.ApproveSuggestionAsync failed.");
                await _unitOfWork.RollbackTransactionAsync();
                return new ErrorResult(Messages.SuggestionError, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> DeclineSuggestionAsync(int suggestionId)
        {
            try
            {
                var suggestion = await _suggestionDal.GetAsync(s => s.Id == suggestionId);
                if (suggestion == null)
                {
                    return new ErrorResult(Messages.SuggestionNotFound, (int)HttpStatusCode.NotFound);
                }

                if (!IsReceiver(suggestion.ReceiverId) && !_currentUser.CanEditOthersOkrs())
                {
                    return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
                }

                // Declining an accepted suggestion would tell the sender "no" about
                // work the receiver already took on.
                if (suggestion.isAccepted)
                {
                    return new ErrorResult(Messages.SuggestionAlreadyAccepted, (int)HttpStatusCode.Conflict);
                }

                await _suggestionDal.DeleteAsync(suggestion);

                if (suggestion.SenderId is int senderId)
                {
                    var keyResult = await _keyResultDal.GetAsync(kr => kr.Id == suggestion.KeyResultId);

                    await _notificationService.NotifyAsync(
                        senderId,
                        NotificationType.SuggestionDeclined,
                        AuditMessages.NotificationSuggestionDeclined,
                        [keyResult?.Title],
                        link: "/team-okrs",
                        referenceId: suggestion.KeyResultId);
                }

                return new SuccessResult(Messages.SuggestionSuccess);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SuggestionManager.DeclineSuggestionAsync failed.");

                return new ErrorResult(Messages.SuggestionError, (int)HttpStatusCode.InternalServerError);
            }
        }

        // Beklenen Okr'da göstermek için
        public async Task<IDataResult<List<SuggestionDetailsViewModel>>> GetSuggestionDetailsAsync(int receiverId)
        {
            if (!IsReceiver(receiverId) && !_currentUser.CanViewOthersOkrs())
            {
                return new ErrorDataResult<List<SuggestionDetailsViewModel>>(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
            }

            try
            {
                var suggestion = await _suggestionDal.GetSuggestionsAsync(receiverId);

                // An empty inbox is the normal case, not a 404.
                return new SuccessDataResult<List<SuggestionDetailsViewModel>>(suggestion ?? []);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SuggestionManager.GetSuggestionDetailsAsync failed.");
                return new ErrorDataResult<List<SuggestionDetailsViewModel>>(Messages.SuggestionError, (int)HttpStatusCode.InternalServerError);
            }
        }

        /// <summary>
        /// A suggestion is private to the user it was sent to. Reading someone
        /// else's inbox asks for TeamOKRs.View and deciding on their behalf for
        /// TeamOKRs.Edit, so a stuck suggestion can still be unblocked.
        /// </summary>
        private bool IsReceiver(int? receiverId) =>
            receiverId is int id && id == _currentUser.UserId;
    }
}
