using FluentValidation;
using OkrManagement.ViewModel.KeyResult;

namespace OkrManagement.Business.ValidationRules.FluentValidation.KeyResult
{
    public class UpdateKeyResultViewModelValidator : AbstractValidator<UpdateKeyResultViewModel>
    {
        public UpdateKeyResultViewModelValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Başlık boş olamaz.")
                .Length(1, 100).WithMessage("Başlık 1 ile 100 karakter arasında olmalıdır.");

            RuleFor(x => x.TargetDate)
                .GreaterThan(DateTime.UtcNow).WithMessage("Hedef tarih gelecekte olmalıdır.")
                .When(x => x.TargetDate.HasValue);
        }
    }
}
