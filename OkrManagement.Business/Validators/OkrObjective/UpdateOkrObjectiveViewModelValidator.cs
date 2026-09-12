using FluentValidation;
using OkrManagement.ViewModel.Objective;
using OkrManagement.Business.Constants;

namespace OkrManagement.Business.Validators.OkrObjective
{
    public class UpdateOkrObjectiveViewModelValidator : AbstractValidator<UpdateOkrObjectiveViewModel>
    {
        public UpdateOkrObjectiveViewModelValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage(ValidationMessages.TitleRequired)
                .Length(1, 100).WithMessage(ValidationMessages.TitleLengthTo100)
                .When(x => x.Title != null);

            RuleFor(x => x.Weight)
                .GreaterThan(0).WithMessage(ValidationMessages.WeightPositive)
                .When(x => x.Weight.HasValue);

            RuleFor(x => x.StatusId)
                .IsInEnum().WithMessage(ValidationMessages.StatusValueInvalid)
                .When(x => x.StatusId.HasValue);

            RuleFor(x => x.Progress)
                .InclusiveBetween(0, 100).WithMessage(ValidationMessages.ProgressRange)
                .When(x => x.Progress.HasValue);
        }
    }
}
