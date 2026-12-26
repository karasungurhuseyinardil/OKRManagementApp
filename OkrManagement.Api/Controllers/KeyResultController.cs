using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.KeyResult;

namespace OkrManagement.Api.Controllers
{

    [ApiController]
    [Authorize]
    public class KeyResultController : BaseController
    {
        private readonly IKeyResultService _keyResultService;

        public KeyResultController(IKeyResultService keyResultService)
        {
            _keyResultService = keyResultService;
        }

        [HttpPost("create")]
        public async Task<IActionResult> CreateIndividualKeyResult([FromBody] AddKeyResultViewModel keyResultViewModel)
        {
            var result = await _keyResultService.CreateKeyResultAsync(keyResultViewModel);

            return HandleResult(result);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> KeyResultDelete([FromRoute] int id)
        {
            var result = await _keyResultService.DeleteKeyResultAsync(id);

            return HandleResult(result);
        }

        /// <summary>Records progress together with its history entry.</summary>
        [HttpPost("{id}/check-in")]
        public async Task<IActionResult> CheckIn([FromRoute] int id, [FromBody] KeyResultCheckInViewModel checkIn)
        {
            return HandleResult(await _keyResultService.CheckInAsync(id, checkIn));
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> KeyResultUpdate(UpdateKeyResultViewModel keyResultViewModel, [FromRoute] int id)
        {
            var result = await _keyResultService.UpdateKeyResultAsync(keyResultViewModel, id);

            return HandleResult(result);
        }
    }
}