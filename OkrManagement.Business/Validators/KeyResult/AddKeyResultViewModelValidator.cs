using FluentValidation;
using OkrManagement.ViewModel.KeyResult;
using OkrManagement.Business.Constants;

namespace OkrManagement.Business.Validators.KeyResult
{
    public class AddKeyResultViewModelValidator : AbstractValidator<AddKeyResultViewModel>
    {
        public AddKeyResultViewModelValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage(ValidationMessages.TitleRequired)
                .Length(3, FieldLimits.Title).WithMessage(ValidationMessages.TitleLengthFrom3);

            RuleFor(x => x.TargetDate)
                .GreaterThan(DateTime.UtcNow).WithMessage(ValidationMessages.TargetDateInFuture);

            RuleFor(x => x.CreatedByUserId)
                .GreaterThan(0).WithMessage(ValidationMessages.CreatedUserIdPositive);

            RuleFor(x => x.OkrObjectiveId)
                .GreaterThan(0).WithMessage(ValidationMessages.ObjectiveIdPositive);

            RuleFor(x => x.Weight)
                .InclusiveBetween(1, 100).WithMessage(ValidationMessages.WeightRange)
                .When(x => x.Weight.HasValue);
        }
    }
}
