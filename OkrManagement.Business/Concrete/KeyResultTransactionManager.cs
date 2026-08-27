using AutoMapper;
using Microsoft.Extensions.Logging;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.KeyResultTransaction;

namespace OkrManagement.Business.Concrete
{
    public class KeyResultTransactionManager : IKeyResultTransactionService
    {
        private readonly IKeyResultTransactionDal _keyResultTransactionDal;
        private readonly IMapper _mapper;
        private readonly ILogger<KeyResultTransactionManager> _logger;

        public KeyResultTransactionManager(IKeyResultTransactionDal keyResultTransactionDal, IMapper mapper,
            ILogger<KeyResultTransactionManager> logger)
        {
            _keyResultTransactionDal = keyResultTransactionDal;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<IResult> CreateKeyResultTransaction(AddKeyResultTransactionViewModel addKeyResultTransactionViewModel)
        {
            try
            {
                var keyResultTransaction = _mapper.Map<KeyResultTransaction>(addKeyResultTransactionViewModel);
                await _keyResultTransactionDal.AddAsync(keyResultTransaction);
                return new SuccessResult(Messages.KeyResultTransactionSuccessAdded);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KeyResultTransactionManager.CreateKeyResultTransaction failed.");
                return new ErrorResult(Messages.KeyResultTransactionFailedAdded, (int)HttpStatusCode.InternalServerError);
            }
        }
    }
}
