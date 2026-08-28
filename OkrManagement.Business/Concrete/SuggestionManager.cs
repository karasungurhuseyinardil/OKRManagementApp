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
        private readonly ILogger<SuggestionManager> _logger;

        public SuggestionManager(ISuggestionDal suggestionDal, IKeyResultDal keyResultDal, IOkrObjectiveDal objectiveDal, IOkrObjectiveUserDal objectiveUserDal, IUnitOfWork unitOfWork, IKeyResultOkrObjectiveDal keyResultOkrObjectiveDal, ICurrentUserService currentUser,
            IPeriodService periodService, INotificationService notificationService,
            ILogger<SuggestionManager> logger)
        {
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

        //Takım Okrlarını kullanıcılara atama işlemi için
        public async Task<IResult> CreateSuggestionAsync(AddSuggestionViewModel suggestionViewModel)
        {
            // The sender is whoever holds the token; never trust the body with it.
            var currentUserId = _currentUser.UserId;
            if (currentUserId > 0)
            {
                suggestionViewModel.SenderId = currentUserId;
            }

            try
            {
                await _suggestionDal.AddSuggestionsAsync(suggestionViewModel);

                var keyResult = await _keyResultDal.GetAsync(kr => kr.Id == suggestionViewModel.KeyResultId);

                await _notificationService.NotifyManyAsync(
                    suggestionViewModel.ReceiverIds,
                    NotificationType.SuggestionReceived,
                    $"Size yeni bir OKR önerisi geldi: {keyResult?.Title}",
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
                    return new ErrorResult("Öneride alıcı bilgisi eksik.", (int)HttpStatusCode.BadRequest);
                }

                // Only the receiver decides on their own suggestion.
                if (!IsReceiverOrElevated(receiverId))
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
                }

                suggestion.isAccepted = true;
                await _suggestionDal.UpdateAsync(suggestion);

                var keyResult = await _keyResultDal.GetAsync(kr => kr.Id == suggestion.KeyResultId);
                if (keyResult == null)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return new ErrorResult(Messages.KeyResultNotFound, (int)HttpStatusCode.NotFound);
                }

                //Atanan key resultları Okr oluşturmak için
                var objective = new OkrObjective
                {
                    Title = keyResult.Title,
                    CreatedDate = DateTime.UtcNow,
                    UpdatedDate = DateTime.UtcNow,
                    Weight = 0,
                    Progress = 0,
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

                if (suggestion.SenderId is int senderId)
                {
                    await _notificationService.NotifyAsync(
                        senderId,
                        NotificationType.SuggestionApproved,
                        $"\"{keyResult.Title}\" önerinizi kabul ettiler.",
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

                if (!IsReceiverOrElevated(suggestion.ReceiverId))
                {
                    return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
                }

                await _suggestionDal.DeleteAsync(suggestion);

                if (suggestion.SenderId is int senderId)
                {
                    var keyResult = await _keyResultDal.GetAsync(kr => kr.Id == suggestion.KeyResultId);

                    await _notificationService.NotifyAsync(
                        senderId,
                        NotificationType.SuggestionDeclined,
                        $"\"{keyResult?.Title}\" önerinizi reddettiler.",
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
            if (!IsReceiverOrElevated(receiverId))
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
        /// A suggestion is private to the user it was sent to. Admins and managers
        /// may act on it as well, so the flow can be unblocked from the admin panel.
        /// </summary>
        private bool IsReceiverOrElevated(int? receiverId) =>
            (receiverId is int id && id == _currentUser.UserId) || _currentUser.IsAdminOrManager();
    }
}
