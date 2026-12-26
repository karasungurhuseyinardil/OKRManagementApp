using FluentValidation;
using OkrManagement.Business.Constants;
using OkrManagement.ViewModel.KeyResult;

namespace OkrManagement.Business.Validators.KeyResult
{
    public class KeyResultCheckInViewModelValidator : AbstractValidator<KeyResultCheckInViewModel>
    {
        public KeyResultCheckInViewModelValidator()
        {
            RuleFor(x => x.Progress)
                .NotNull().WithMessage(ValidationMessages.ProgressRange)
                .InclusiveBetween(0, 100).WithMessage(ValidationMessages.ProgressRange)
                .When(x => x.Value is null);

            RuleFor(x => x.Value)
                .PrecisionScale(FieldLimits.ValuePrecision, FieldLimits.ValueScale, true)
                .WithMessage(ValidationMessages.MeasureValueRange);

            RuleFor(x => x.Note)
                .MaximumLength(FieldLimits.CheckInNote).WithMessage(ValidationMessages.ContentMax1000);
        }
    }
}
