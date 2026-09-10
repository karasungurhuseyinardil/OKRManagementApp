using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OkrManagement.Business.Abstract;
using OkrManagement.Common.Security;
using OkrManagement.ViewModel.Period;

namespace OkrManagement.Api.Controllers
{
    [ApiController]
    public class PeriodController : BaseController
    {
        private readonly IPeriodService _periodService;

        public PeriodController(IPeriodService periodService)
        {
            _periodService = periodService;
        }

        /// <summary>Every period, newest first. Readable by anyone signed in: the
        /// period picker is on every OKR view.</summary>
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<PeriodViewModel>))]
        [HttpGet]
        public async Task<IActionResult> GetAllPeriods()
        {
            var result = await _periodService.GetAllPeriodsAsync();

            return HandleData(result);
        }

        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PeriodViewModel))]
        [HttpGet("current")]
        public async Task<IActionResult> GetCurrentPeriod()
        {
            var result = await _periodService.GetCurrentPeriodAsync();

            return HandleData(result);
        }

        [HttpPost]
        [Authorize(Policy = AppPolicies.PeriodsAdd)]
        public async Task<IActionResult> CreatePeriod([FromBody] AddPeriodViewModel periodViewModel)
        {
            var result = await _periodService.CreatePeriodAsync(periodViewModel);

            return HandleResult(result);
        }

        [HttpPut("{id}")]
        [Authorize(Policy = AppPolicies.PeriodsEdit)]
        public async Task<IActionResult> UpdatePeriod([FromRoute] int id, [FromBody] UpdatePeriodViewModel periodViewModel)
        {
            var result = await _periodService.UpdatePeriodAsync(id, periodViewModel);

            return HandleResult(result);
        }

        /// <summary>Moves the current-period flag onto this period.</summary>
        [HttpPost("{id}/current")]
        [Authorize(Policy = AppPolicies.PeriodsEdit)]
        public async Task<IActionResult> SetCurrentPeriod([FromRoute] int id)
        {
            var result = await _periodService.SetCurrentPeriodAsync(id);

            return HandleResult(result);
        }

        /// <summary>
        /// Marks the cycle finished. Its objectives keep reading and reporting;
        /// nothing writes to them afterwards.
        /// </summary>
        [HttpPost("{id}/close")]
        [Authorize(Policy = AppPolicies.PeriodsEdit)]
        public async Task<IActionResult> ClosePeriod([FromRoute] int id)
        {
            var result = await _periodService.ClosePeriodAsync(id);

            return HandleResult(result);
        }

        [HttpPost("{id}/reopen")]
        [Authorize(Policy = AppPolicies.PeriodsEdit)]
        public async Task<IActionResult> ReopenPeriod([FromRoute] int id)
        {
            var result = await _periodService.ReopenPeriodAsync(id);

            return HandleResult(result);
        }

        [HttpDelete("{id}")]
        [Authorize(Policy = AppPolicies.PeriodsDelete)]
        public async Task<IActionResult> DeletePeriod([FromRoute] int id)
        {
            var result = await _periodService.DeletePeriodAsync(id);

            return HandleResult(result);
        }
    }
}
