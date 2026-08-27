namespace OkrManagement.ViewModel.Suggestion
{
    public class SuggestionDetailsViewModel
    {
        public int SuggestionId { get; set; }
        public string SenderFullName { get; set; } = string.Empty;
        public string ReceiverFullName { get; set; } = string.Empty;
        public string KeyResultTitle { get; set; } = string.Empty;
    }
}
