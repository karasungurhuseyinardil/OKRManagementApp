using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Common.Security;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Suggestion;

namespace OkrManagement.Api.Controllers
{
    [ApiController]
    [Authorize]
    public class SuggestionController : BaseController
    {
        private readonly ISuggestionService _suggestionService;

        public SuggestionController(ISuggestionService suggestionService)
        {
            _suggestionService = suggestionService;
        }

        // Offering a key result to someone hands them work; that is a team action.
        [HttpPost("add")]
        [Authorize(Policy = AppPolicies.TeamOkrsAdd)]
        public async Task<IActionResult> CreateSuggestions([FromBody] AddSuggestionViewModel suggestionViewModel)
        {
            var result = await _suggestionService.CreateSuggestionAsync(suggestionViewModel);

            return HandleResult(result);
        }

        [HttpPost("approve/{suggestionId}")] //Bekleyen Okr Kabul etme işlemi
        public async Task<IActionResult> ApproveSuggestion([FromRoute] int suggestionId)
        {
            var result = await _suggestionService.ApproveSuggestionAsync(suggestionId);

            return HandleResult(result);
        }

        [HttpDelete("{Id}")] //Bekleyen Okr Red etme işlemi
        public async Task<IActionResult> DeclineSuggestion([FromRoute] int Id)
        {
            var result = await _suggestionService.DeclineSuggestionAsync(Id);

            return HandleResult(result);
        }

        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SuggestionDetailsViewModel))]
        [HttpGet("{receiverId}")]
        public async Task<IActionResult> GetSuggestionDetails([FromRoute] int receiverId)
        {
            var result = await _suggestionService.GetSuggestionDetailsAsync(receiverId);

            return HandleData(result);
        }
    }
}
