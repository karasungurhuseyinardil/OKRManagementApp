using FluentValidation;
using OkrManagement.ViewModel.Period;

namespace OkrManagement.Business.Validators.Period
{
    public class AddPeriodViewModelValidator : AbstractValidator<AddPeriodViewModel>
    {
        public AddPeriodViewModelValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Dönem adı boş girilemez.")
                .MaximumLength(50).WithMessage("Dönem adı en fazla 50 karakter olabilir.");

            RuleFor(x => x.StartDate)
                .NotEmpty().WithMessage("Başlangıç tarihi boş girilemez.");

            RuleFor(x => x.EndDate)
                .NotEmpty().WithMessage("Bitiş tarihi boş girilemez.")
                .GreaterThan(x => x.StartDate).WithMessage("Bitiş tarihi başlangıç tarihinden sonra olmalıdır.");
        }
    }
}
