using FluentValidation;
using OkrManagement.ViewModel.Objective;
using OkrManagement.Business.Constants;
using OkrManagement.Common.Enum;

namespace OkrManagement.Business.Validators.OkrObjective
{
    public class UpdateOkrObjectiveViewModelValidator : AbstractValidator<UpdateOkrObjectiveViewModel>
    {
        public UpdateOkrObjectiveViewModelValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage(ValidationMessages.TitleRequired)
                .MaximumLength(FieldLimits.Title).WithMessage(ValidationMessages.TitleMaxLength)
                .When(x => x.Title != null);

            RuleFor(x => x.Weight)
                .GreaterThan(0).WithMessage(ValidationMessages.WeightPositive)
                .When(x => x.Weight.HasValue);

            RuleFor(x => x.StatusId)
                // Not IsInEnum: the field is a number, and IsInEnum refuses every number.
                .Must(statusId => Enum.IsDefined(typeof(OkrStatus), statusId!.Value)).WithMessage(ValidationMessages.StatusValueInvalid)
                .When(x => x.StatusId.HasValue);

            RuleFor(x => x.Progress)
                .InclusiveBetween(0, 100).WithMessage(ValidationMessages.ProgressRange)
                .When(x => x.Progress.HasValue);
        }
    }
}
