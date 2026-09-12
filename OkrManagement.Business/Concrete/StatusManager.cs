using AutoMapper;
using Microsoft.Extensions.Logging;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.ViewModel.Status;

namespace OkrManagement.Business.Concrete
{
    public class StatusManager : IStatusService
    {
        private readonly IStatusDal _statusDal;
        private readonly IMapper _mapper;
        private readonly ILogger<StatusManager> _logger;

        public StatusManager(IStatusDal statusDal, IMapper mapper,
            ILogger<StatusManager> logger)
        {
            _statusDal = statusDal;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<IDataResult<List<StatusViewModel>>> GetAllStatusesAsync()
        {
            try
            {
                var statuses = await _statusDal.GetAllAsync(s => s.IsActive);
                var statusViewModels = _mapper.Map<List<StatusViewModel>>(statuses);
                return new SuccessDataResult<List<StatusViewModel>>(statusViewModels, Messages.StatusesListed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "StatusManager.GetAllStatusesAsync failed.");
                return new ErrorDataResult<List<StatusViewModel>>(
                    Messages.StatusesFailedListed, (int)HttpStatusCode.InternalServerError);
            }
        }
    }
}