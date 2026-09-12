using FluentValidation;
using OkrManagement.ViewModel.Objective;
using OkrManagement.Business.Constants;

namespace OkrManagement.Business.Validators.OkrObjective
{
    public class CarryOverObjectivesViewModelValidator : AbstractValidator<CarryOverObjectivesViewModel>
    {
        public CarryOverObjectivesViewModelValidator()
        {
            RuleFor(x => x.FromPeriodId)
                .GreaterThan(0).WithMessage(ValidationMessages.SourcePeriodRequired);

            RuleFor(x => x.ToPeriodId)
                .GreaterThan(0).WithMessage(ValidationMessages.TargetPeriodRequired)
                .NotEqual(x => x.FromPeriodId).WithMessage(ValidationMessages.PeriodsMustDiffer);
        }
    }
}
