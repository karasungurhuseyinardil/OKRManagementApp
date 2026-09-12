using FluentValidation;
using OkrManagement.ViewModel.Suggestion;
using OkrManagement.Business.Constants;

namespace OkrManagement.Business.Validators.Suggestion
{
    public class AddSuggestionViewModelValidator : AbstractValidator<AddSuggestionViewModel>
    {
        public AddSuggestionViewModelValidator()
        {
            RuleFor(x => x.KeyResultId)
                .GreaterThan(0).WithMessage(ValidationMessages.KeyResultIdRequired);

            RuleFor(x => x.SenderId)
                .GreaterThan(0).WithMessage(ValidationMessages.SenderIdPositive);

            RuleFor(x => x.ReceiverIds)
                .NotEmpty().WithMessage(ValidationMessages.ReceiversRequired)
                .Must(x => x.All(id => id > 0)).WithMessage(ValidationMessages.ReceiverIdsPositive);
        }
    }
}
