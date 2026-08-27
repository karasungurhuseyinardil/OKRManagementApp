using Microsoft.AspNetCore.Mvc;
using OkrManagement.Business.Abstract;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.KeyResultTransaction;

namespace OkrManagement.Api.Controllers
{
    [ApiController]
    public class KeyResultTransactionController : BaseController
    {
        private readonly IKeyResultTransactionService _keyResultTransactionService;

        public KeyResultTransactionController(IKeyResultTransactionService keyResultTransactionService)
        {
            _keyResultTransactionService = keyResultTransactionService;
        }

        [HttpPost("create")]
        public async Task<IActionResult> CreateKeyResultTransaction([FromBody] AddKeyResultTransactionViewModel addKeyResultTransaction)
        {
            var result = await _keyResultTransactionService.CreateKeyResultTransaction(addKeyResultTransaction);
            
            return HandleResult(result);
        }
    }
}
