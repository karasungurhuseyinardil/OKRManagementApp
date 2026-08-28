using Microsoft.AspNetCore.Mvc;
using OkrManagement.Business.Abstract;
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

        /// <summary>Progress history for one key result, newest first.</summary>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<KeyResultTransactionViewModel>))]
        [HttpGet("{keyResultId}")]
        public async Task<IActionResult> GetKeyResultTransactions([FromRoute] int keyResultId)
        {
            var result = await _keyResultTransactionService.GetKeyResultTransactionsAsync(keyResultId);

            return HandleData(result);
        }
    }
}
