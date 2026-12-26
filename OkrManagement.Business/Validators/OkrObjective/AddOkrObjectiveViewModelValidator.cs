using FluentValidation;
using OkrManagement.ViewModel.Objective;
using OkrManagement.Business.Constants;

namespace OkrManagement.Business.Validators.OkrObjective
{
    public class AddOkrObjectiveViewModelValidator : AbstractValidator<AddOkrObjectiveViewModel>
    {
        public AddOkrObjectiveViewModelValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage(ValidationMessages.TitleRequired)
                .MaximumLength(FieldLimits.Title).WithMessage(ValidationMessages.TitleMaxLength);

            RuleFor(x => x.Weight)
                .GreaterThan(0).WithMessage(ValidationMessages.WeightPositive);

            RuleFor(x => x.CreatedByUserId)
                .GreaterThan(0).WithMessage(ValidationMessages.CreatedUserIdPositive);
        }
    }
}
