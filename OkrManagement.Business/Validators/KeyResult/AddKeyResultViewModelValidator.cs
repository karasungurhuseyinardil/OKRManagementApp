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

            RuleFor(x => x.TargetValue)
                .PrecisionScale(FieldLimits.ValuePrecision, FieldLimits.ValueScale, true)
                .WithMessage(ValidationMessages.MeasureValueRange);

            RuleFor(x => x.StartValue)
                .PrecisionScale(FieldLimits.ValuePrecision, FieldLimits.ValueScale, true)
                .WithMessage(ValidationMessages.MeasureValueRange);

            RuleFor(x => x.Unit)
                .MaximumLength(FieldLimits.Unit).WithMessage(ValidationMessages.UnitMaxLength);

            RuleFor(x => x.TargetValue)
                .NotNull().WithMessage(ValidationMessages.MeasureTargetRequired)
                .When(x => x.StartValue.HasValue || !string.IsNullOrWhiteSpace(x.Unit));

            RuleFor(x => x.TargetValue)
                .Must((model, target) => target != (model.StartValue ?? 0))
                .WithMessage(ValidationMessages.MeasureTargetEqualsStart)
                .When(x => x.TargetValue.HasValue);
        }
    }
}
