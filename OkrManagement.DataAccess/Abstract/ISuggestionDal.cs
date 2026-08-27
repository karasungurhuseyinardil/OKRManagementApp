using OkrManagement.Core.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Suggestion;

namespace OkrManagement.DataAccess.Abstract
{
    public interface ISuggestionDal : IEntityRepository<Suggestion>
    {
        Task AddSuggestionsAsync(AddSuggestionViewModel suggestionViewModel);
        Task<List<SuggestionDetailsViewModel>?> GetSuggestionsAsync(int receiverId);
    }
}
