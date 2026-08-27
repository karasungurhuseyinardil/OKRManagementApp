using Microsoft.AspNetCore.Mvc;
using OkrManagement.Business.Abstract;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.CompanyObjective;
using OkrManagement.ViewModel.Objective;
using OkrManagement.ViewModel.OkrObjectiveTransaction;

namespace OkrManagement.Api.Controllers
{
    [ApiController]
    public class OkrObjectiveTransactionController : BaseController
    {
        private readonly IOkrObjectiveTransactionService _okrObjectiveTransactionService;

        public OkrObjectiveTransactionController(IOkrObjectiveTransactionService okrObjectiveTransactionService)
        {
            _okrObjectiveTransactionService = okrObjectiveTransactionService;
        }


        [HttpPost]
        public async Task<IActionResult> CreateOkrObjectiveTransaction([FromBody] AddOkrObjectiveTransactionViewModel okrObjectiveTransactionViewModel)
        {
            var result = await _okrObjectiveTransactionService.CreateOkrObjectiveTransaction(okrObjectiveTransactionViewModel);

            return HandleResult(result);
        }

        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(CompanyObjectiveViewModel))]
        [HttpGet("{okrObjectiveId}")]
        public async Task<IActionResult> GetOkrObjectiveTransactions([FromRoute] int okrObjectiveId)
        {
            var result = await _okrObjectiveTransactionService.GetOkrObjectiveTransactionAsync(okrObjectiveId);

            return HandleData(result);
        }
    }
}
