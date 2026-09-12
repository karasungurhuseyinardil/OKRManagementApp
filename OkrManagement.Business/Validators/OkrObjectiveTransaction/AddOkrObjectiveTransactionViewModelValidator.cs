using FluentValidation;
using OkrManagement.Common.Enum;
using OkrManagement.ViewModel.OkrObjectiveTransaction;
using OkrManagement.Business.Constants;

namespace OkrManagement.Business.Validators.OkrObjectiveTransaction
{
    public class AddOkrObjectiveTransactionViewModelValidator : AbstractValidator<AddOkrObjectiveTransactionViewModel>
    {
        public AddOkrObjectiveTransactionViewModelValidator()
        {
            RuleFor(x => x.OkrObjectiveId)
                .NotEmpty().WithMessage(ValidationMessages.ObjectiveIdPositive)
                .GreaterThan(0).WithMessage(ValidationMessages.ObjectiveIdPositive);

            RuleFor(x => x.Content)
                .NotEmpty().WithMessage(ValidationMessages.ContentRequired)
                .MaximumLength(500).WithMessage(ValidationMessages.ContentMax500);

            // UpdatedByUserId is not checked: the server takes it from the token.
            RuleFor(x => x.StatusId)
                .Must(statusId => Enum.IsDefined(typeof(OkrStatus), statusId))
                .WithMessage(ValidationMessages.StatusInvalid);
        }
    }
}
