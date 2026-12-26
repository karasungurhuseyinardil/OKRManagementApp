using FluentValidation;
using OkrManagement.ViewModel.KeyResult;
using OkrManagement.Business.Constants;

namespace OkrManagement.Business.Validators.KeyResult
{
    public class UpdateKeyResultViewModelValidator : AbstractValidator<UpdateKeyResultViewModel>
    {
        public UpdateKeyResultViewModelValidator()
        {
            // Every field is optional: the rules describe what a value has to look
            // like when it is sent, not that it has to be sent.
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage(ValidationMessages.TitleRequired)
                .MaximumLength(FieldLimits.Title).WithMessage(ValidationMessages.TitleMaxLength)
                .When(x => x.Title is not null);

            RuleFor(x => x.TargetDate)
                .GreaterThan(DateTime.UtcNow).WithMessage(ValidationMessages.TargetDateInFuture)
                .When(x => x.TargetDate.HasValue);

            RuleFor(x => x.Progress)
                .InclusiveBetween(0, 100).WithMessage(ValidationMessages.ProgressRange)
                .When(x => x.Progress.HasValue);

            RuleFor(x => x.Weight)
                .InclusiveBetween(1, 100).WithMessage(ValidationMessages.WeightRange)
                .When(x => x.Weight.HasValue);

            RuleFor(x => x.TargetValue)
                .PrecisionScale(FieldLimits.ValuePrecision, FieldLimits.ValueScale, true)
                .WithMessage(ValidationMessages.MeasureValueRange);

            RuleFor(x => x.StartValue)
                .PrecisionScale(FieldLimits.ValuePrecision, FieldLimits.ValueScale, true)
                .WithMessage(ValidationMessages.MeasureValueRange);

            RuleFor(x => x.Unit)
                .MaximumLength(FieldLimits.Unit).WithMessage(ValidationMessages.UnitMaxLength);
        }
    }
}
