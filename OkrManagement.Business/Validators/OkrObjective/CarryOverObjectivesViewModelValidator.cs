using FluentValidation;
using OkrManagement.ViewModel.Objective;

namespace OkrManagement.Business.Validators.OkrObjective
{
    public class CarryOverObjectivesViewModelValidator : AbstractValidator<CarryOverObjectivesViewModel>
    {
        public CarryOverObjectivesViewModelValidator()
        {
            RuleFor(x => x.FromPeriodId)
                .GreaterThan(0).WithMessage("Kaynak dönem seçilmelidir.");

            RuleFor(x => x.ToPeriodId)
                .GreaterThan(0).WithMessage("Hedef dönem seçilmelidir.")
                .NotEqual(x => x.FromPeriodId).WithMessage("Kaynak ve hedef dönem aynı olamaz.");
        }
    }
}
