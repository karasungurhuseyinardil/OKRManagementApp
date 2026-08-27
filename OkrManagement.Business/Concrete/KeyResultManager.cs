using AutoMapper;
using Microsoft.Extensions.Logging;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Business.Extensions;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.KeyResult;
using OkrManagement.Core.Abstractions;
using System.Security.Claims;

namespace OkrManagement.Business.Concrete
{
    public class KeyResultManager : IKeyResultService
    {
        private readonly IKeyResultDal _keyResultDal;
        private readonly IMapper _mapper;
        private readonly ICurrentUserService _currentUser;
        private readonly ILogger<KeyResultManager> _logger;

        public KeyResultManager(IKeyResultDal keyResultDal, IMapper mapper, ICurrentUserService currentUser,
            ILogger<KeyResultManager> logger)
        {
            _keyResultDal = keyResultDal;
            _mapper = mapper;
            _currentUser = currentUser;
            _logger = logger;
        }

        public async Task<IDataResult<int>> CreateKeyResultAsync(AddKeyResultViewModel keyResultViewModel)
        {
            // Force CreatedByUserId to be the current user from the token
            var currentUserId = _currentUser.UserId;
            if (currentUserId > 0)
            {
                keyResultViewModel.CreatedByUserId = currentUserId;
            }

            var keyResult = _mapper.Map<KeyResult>(keyResultViewModel);
            keyResult.OwnerId = keyResultViewModel.CreatedByUserId;
            keyResult.Progress = 0;
            keyResult.CreatedDate = DateTime.UtcNow;
            keyResult.UpdatedDate = DateTime.UtcNow;
            keyResult.IsActive = true;

            try
            {
                await _keyResultDal.AddAsync(keyResult);

                return new SuccessDataResult<int>(keyResult.Id, Messages.KeyResultSuccessAdded);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KeyResultManager.CreateKeyResultAsync failed.");
                return new ErrorDataResult<int>(default, Messages.KeyResultFailedAdded, (int)HttpStatusCode.InternalServerError);
            }
        }


        public async Task<IResult> DeleteKeyResultAsync(int id)
        {
            try
            {
                var existingKeyResult = await _keyResultDal.GetAsync(kr => kr.Id == id);

                if (existingKeyResult == null)
                {
                    return new ErrorResult(Messages.KeyResultNotFound, (int)HttpStatusCode.NotFound);
                }

                 // Check ownership
                var currentUserId = _currentUser.UserId;
                
                var isAdminOrManager = _currentUser.IsAdminOrManager();

                if (existingKeyResult.OwnerId != currentUserId && !isAdminOrManager)
                {
                    return new ErrorResult("You are not authorized to delete this key result.", (int)HttpStatusCode.Forbidden);
                }

                await _keyResultDal.DeleteAsync(existingKeyResult);
                return new SuccessResult(Messages.KeyResultSuccessDeleted);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KeyResultManager.DeleteKeyResultAsync failed.");
                return new ErrorResult(Messages.KeyResultFailedDeleted, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> UpdateKeyResultAsync(UpdateKeyResultViewModel keyResultViewModel, int id)
        {
            try
            {
                var existingKeyResult = await _keyResultDal.GetAsync(kr => kr.Id == id);

                if (existingKeyResult == null)
                {
                    return new ErrorResult(Messages.KeyResultNotFound, (int)HttpStatusCode.NotFound);
                }

                // Check ownership
                var currentUserId = _currentUser.UserId;
                
                var isAdminOrManager = _currentUser.IsAdminOrManager();

                // Assuming OwnerId is the field on KeyResult
                if (existingKeyResult.OwnerId != currentUserId && !isAdminOrManager)
                {
                    return new ErrorResult("You are not authorized to update this key result.", (int)HttpStatusCode.Forbidden);
                }

                existingKeyResult.Title = keyResultViewModel.Title;
                if (keyResultViewModel.TargetDate.HasValue)
                {
                    existingKeyResult.TargetDate = keyResultViewModel.TargetDate.Value;
                }
                existingKeyResult.UpdatedDate = DateTime.UtcNow;

                await _keyResultDal.UpdateAsync(existingKeyResult);
                return new SuccessResult(Messages.KeyResultSuccessUpdated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KeyResultManager.UpdateKeyResultAsync failed.");
                return new ErrorResult(Messages.KeyResultFailedUpdated, (int)HttpStatusCode.InternalServerError);
            }
        }
    }
}