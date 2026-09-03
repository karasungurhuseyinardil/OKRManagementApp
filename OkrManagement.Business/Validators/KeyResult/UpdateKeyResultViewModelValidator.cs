using FluentValidation;
using OkrManagement.ViewModel.KeyResult;

namespace OkrManagement.Business.Validators.KeyResult
{
    public class UpdateKeyResultViewModelValidator : AbstractValidator<UpdateKeyResultViewModel>
    {
        public UpdateKeyResultViewModelValidator()
        {
            // Every field is optional: the rules describe what a value has to look
            // like when it is sent, not that it has to be sent.
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Başlık boş olamaz.")
                .Length(1, 100).WithMessage("Başlık 1 ile 100 karakter arasında olmalıdır.")
                .When(x => x.Title is not null);

            RuleFor(x => x.TargetDate)
                .GreaterThan(DateTime.UtcNow).WithMessage("Hedef tarih gelecekte olmalıdır.")
                .When(x => x.TargetDate.HasValue);

            RuleFor(x => x.Progress)
                .InclusiveBetween(0, 100).WithMessage("İlerleme 0 ile 100 arasında olmalıdır.")
                .When(x => x.Progress.HasValue);

            RuleFor(x => x.Weight)
                .InclusiveBetween(1, 100).WithMessage("Ağırlık 1 ile 100 arasında olmalıdır.")
                .When(x => x.Weight.HasValue);
        }
    }
}
