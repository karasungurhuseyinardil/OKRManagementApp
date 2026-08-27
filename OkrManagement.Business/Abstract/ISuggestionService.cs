using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Suggestion;

namespace OkrManagement.Business.Abstract
{
    public interface ISuggestionService
    {
        Task<IResult> CreateSuggestionAsync(AddSuggestionViewModel suggestionViewModel);
        Task<IResult> ApproveSuggestionAsync(int suggestionId);
        Task<IDataResult<List<SuggestionDetailsViewModel>>> GetSuggestionDetailsAsync(int receiverId);
        Task<IResult> DeclineSuggestionAsync(int suggestionId);
    }
}
