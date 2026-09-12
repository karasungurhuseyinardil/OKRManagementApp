using FluentValidation;
using OkrManagement.ViewModel.Period;
using OkrManagement.Business.Constants;

namespace OkrManagement.Business.Validators.Period
{
    public class AddPeriodViewModelValidator : AbstractValidator<AddPeriodViewModel>
    {
        public AddPeriodViewModelValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage(ValidationMessages.PeriodNameRequired)
                .MaximumLength(50).WithMessage(ValidationMessages.PeriodNameMaxLength);

            RuleFor(x => x.StartDate)
                .NotEmpty().WithMessage(ValidationMessages.StartDateRequired);

            RuleFor(x => x.EndDate)
                .NotEmpty().WithMessage(ValidationMessages.EndDateRequired)
                .GreaterThan(x => x.StartDate).WithMessage(ValidationMessages.EndDateAfterStart);
        }
    }
}
