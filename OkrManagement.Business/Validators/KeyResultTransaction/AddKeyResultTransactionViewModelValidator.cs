using FluentValidation;
using OkrManagement.ViewModel.KeyResultTransaction;
using OkrManagement.Business.Constants;

namespace OkrManagement.Business.Validators.KeyResultTransaction
{
    public class AddKeyResultTransactionViewModelValidator : AbstractValidator<AddKeyResultTransactionViewModel>
    {
        public AddKeyResultTransactionViewModelValidator()
        {
            RuleFor(x => x.KeyResultId)
                .NotEmpty().WithMessage(ValidationMessages.KeyResultIdRequired)
                .GreaterThan(0).WithMessage(ValidationMessages.KeyResultIdRequired);

            RuleFor(x => x.Content)
                .NotEmpty().WithMessage(ValidationMessages.ContentRequired)
                .MaximumLength(1000).WithMessage(ValidationMessages.ContentMax1000);

            RuleFor(x => x.EndingRate)
                // No NotEmpty: it refuses 0, and going back to zero is a real check-in.
                .InclusiveBetween(0, 100).WithMessage(ValidationMessages.TargetRateRange);

            RuleFor(x => x.UpdatedByUserId)
                .NotEmpty().When(x => x.UpdatedByUserId.HasValue).WithMessage(ValidationMessages.UpdatedUserIdRequired);            
        }
    }
}
